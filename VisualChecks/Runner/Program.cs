using FrostBound.VisualChecks;

if (args is ["--self-test"])
{
    Frames.SelfTest();
    Pose.CheckLive();
    Console.WriteLine("PASS — visual classifier controls");
    return 0;
}
var report = new Report();
if (args is ["--live", var liveId, var liveOutput])
{
    new Session(liveId, liveOutput, report).RunLive();
    return 0;
}
if (args is ["--verify", var folder]) return report.Finish(folder, false);
if (args is not ["--run", var id, var output]) throw new ArgumentException("Use VisualChecks/Run.ps1");

try
{
    new Session(id, output, report).Run();
}
catch (Exception ex)
{
    report.Errors.Add(ex.ToString());
}
report.ValidateRun(output);
return report.Finish(output, true);
