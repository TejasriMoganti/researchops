using Microsoft.Data.SqlClient;
using System.Collections.Concurrent;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var db = builder.Configuration.GetConnectionString("Research") ?? throw new InvalidOperationException("Set ConnectionStrings__Research");
bool initialized = false;
var gate = new SemaphoreSlim(1);
var logs = new ConcurrentQueue<Diagnostic>();
string[] tenants = ["north", "west", "central"];
void Log(string tenant,string source,string level,string message,string id) {
    logs.Enqueue(new(DateTimeOffset.UtcNow,tenant,source,level,message,id));
    while(logs.Count > 500) logs.TryDequeue(out _);
}
async Task<SqlConnection> Connect() { var c = new SqlConnection(db); try { await c.OpenAsync(); if (initialized) c.ChangeDatabase("ResearchOps"); return c; } catch { await c.DisposeAsync(); throw; } }
async Task Init() {
    await using var c = await Connect();
    await using(var create = new SqlCommand("IF DB_ID('ResearchOps') IS NULL CREATE DATABASE ResearchOps",c)) await create.ExecuteNonQueryAsync();
    c.ChangeDatabase("ResearchOps");
    await using var cmd = new SqlCommand("""
    IF OBJECT_ID('dbo.Tenants') IS NULL CREATE TABLE dbo.Tenants(Id nvarchar(30) PRIMARY KEY, Version int NOT NULL);
    IF OBJECT_ID('dbo.Proposals') IS NULL CREATE TABLE dbo.Proposals(Id int IDENTITY PRIMARY KEY, Tenant nvarchar(30) NOT NULL REFERENCES dbo.Tenants(Id), Title nvarchar(200) NOT NULL);
    IF OBJECT_ID('dbo.UpgradeHistory') IS NULL CREATE TABLE dbo.UpgradeHistory(Id int IDENTITY PRIMARY KEY, Tenant nvarchar(30), Version int, AtUtc datetime2 DEFAULT SYSUTCDATETIME());
    INSERT INTO dbo.Tenants SELECT v.Id,1 FROM (VALUES ('north'),('west'),('central')) v(Id) WHERE NOT EXISTS(SELECT 1 FROM dbo.Tenants t WHERE t.Id=v.Id);
    INSERT INTO dbo.Proposals(Tenant,Title) SELECT Id,'Synthetic research proposal' FROM dbo.Tenants t WHERE NOT EXISTS(SELECT 1 FROM dbo.Proposals p WHERE p.Tenant=t.Id);
    """,c); await cmd.ExecuteNonQueryAsync();
}
for(int i=0;;i++) { try { await Init(); break; } catch(SqlException) when(i<29) { await Task.Delay(2000); } }
initialized = true;
app.UseDefaultFiles(); app.UseStaticFiles();
app.MapGet("/api/health", async () => { try { await using var c=await Connect(); return Results.Ok(new { database="ready" }); } catch(SqlException) { return Results.StatusCode(503); } });
app.MapGet("/api/tenants", async () => {
    await using var c=await Connect(); await using var cmd=new SqlCommand("SELECT Id,Version,(SELECT COUNT(*) FROM dbo.Proposals p WHERE p.Tenant=t.Id) FROM dbo.Tenants t ORDER BY Id",c);
    await using var r=await cmd.ExecuteReaderAsync(); var rows=new List<object>(); while(await r.ReadAsync()) rows.Add(new { id=r.GetString(0),version=r.GetInt32(1),proposals=r.GetInt32(2) }); return rows;
});
app.MapGet("/api/logs", () => logs.ToArray().Reverse());
app.MapPost("/api/tenants/{tenant}/upgrade", (string tenant, Change request) => ChangeVersion(tenant,2,request.Failure));
app.MapPost("/api/tenants/{tenant}/rollback", (string tenant) => ChangeVersion(tenant,1,null));
async Task<IResult> ChangeVersion(string tenant,int target,string? failure) {
    if(!tenants.Contains(tenant) || failure is not (null or "smtp" or "database" or "config")) return Results.BadRequest();
    var id=Guid.NewGuid().ToString(); await gate.WaitAsync();
    try {
        Log(tenant,"application","INFO","Starting readiness checks",id);
        await using var c=await Connect(); await using var tx=(SqlTransaction)await c.BeginTransactionAsync();
        async Task<int> Scalar(string sql) { await using var cmd=new SqlCommand(sql,c,tx); cmd.Parameters.AddWithValue("@tenant",tenant); return Convert.ToInt32(await cmd.ExecuteScalarAsync()); }
        var before=await Scalar("SELECT COUNT(*) FROM dbo.Proposals WHERE Tenant=@tenant");
        var current=await Scalar("SELECT Version FROM dbo.Tenants WHERE Id=@tenant");
        if(current==target) return Results.Conflict(new { message="Already at requested version" });
        await using(var cmd=new SqlCommand("UPDATE dbo.Tenants SET Version=@version WHERE Id=@tenant; INSERT INTO dbo.UpgradeHistory(Tenant,Version) VALUES(@tenant,@version);",c,tx)) { cmd.Parameters.AddWithValue("@tenant",tenant); cmd.Parameters.AddWithValue("@version",target); await cmd.ExecuteNonQueryAsync(); }
        if(failure!=null) { Log(tenant,failure=="smtp"?"SMTP (simulated)":failure=="config"?"IIS (simulated)":"SQL (simulated)","ERROR",$"Injected {failure} failure",id); await tx.RollbackAsync(); Log(tenant,"application","WARN","Transaction rolled back",id); return Results.Conflict(new { message="Simulated failure; changes rolled back",correlationId=id }); }
        if(before!=await Scalar("SELECT COUNT(*) FROM dbo.Proposals WHERE Tenant=@tenant")) throw new InvalidOperationException("Proposal count changed");
        await tx.CommitAsync(); Log(tenant,"application","INFO",$"Version {target} committed; proposal count validated",id); return Results.Ok(new { version=target,proposals=before,correlationId=id });
    } catch(Exception) { Log(tenant,"application","ERROR","Operation failed; inspect database connectivity and server logs",id); return Results.Problem("Operation failed",statusCode:500); } finally { gate.Release(); }
}
app.Run();
record Change(string? Failure);
record Diagnostic(DateTimeOffset At,string Tenant,string Source,string Level,string Message,string CorrelationId);
