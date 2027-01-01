using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;
using System.Numerics;
using System.Threading.Tasks;

namespace RaidAutopilot.Core.Ipc;

// Walking through MappingTheRealm. It runs one route at a time for every plugin: a route is a Task
// that ends on arrival, on Stop or on failure, and a new one is refused while another is still winding down.
internal sealed class Navigator
{
    public const string Name = "MappingTheRealm";

    private const string MoveToGate = "MappingTheRealm.MoveToWithOptions";
    private const string StopGate = "MappingTheRealm.Stop";
    private const string IsPathingGate = "MappingTheRealm.IsPathing";

    // The part of MappingTheRealm's movement options used here; Dalamud converts it by shape.
    private sealed record RouteOptions(bool UseJumps);

    private static readonly RouteOptions OnFoot = new(UseJumps: false);

    private readonly ICallGateSubscriber<Vector3, bool, RouteOptions?, Task> moveTo;
    private readonly ICallGateSubscriber<object> stop;
    private readonly ICallGateSubscriber<bool> isPathing;

    private Task route = Task.CompletedTask;

    public Navigator()
    {
        moveTo = Svc.PluginInterface.GetIpcSubscriber<Vector3, bool, RouteOptions?, Task>(MoveToGate);
        stop = Svc.PluginInterface.GetIpcSubscriber<object>(StopGate);
        isPathing = Svc.PluginInterface.GetIpcSubscriber<bool>(IsPathingGate);
    }

    public bool Available => moveTo.HasFunction;

    public bool Busy => !route.IsCompleted;

    public Vector3 Destination { get; private set; }

    // False when the route could not be requested; the caller simply tries again later.
    public bool MoveTo(Vector3 destination)
    {
        if (!Available || Busy)
        {
            return false;
        }

        try
        {
            if (isPathing.HasFunction && isPathing.InvokeFunc())
            {
                return false;
            }

            route = moveTo.InvokeFunc(destination, false, OnFoot);
            Destination = destination;
            route.ContinueWith(static task => RunLog.Debug($"Route ended early: {task.Exception!.GetBaseException().Message}"),
                TaskContinuationOptions.OnlyOnFaulted);
            return true;
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, "MappingTheRealm refused the route");
            return false;
        }
    }

    public void Stop()
    {
        if (!Busy || !stop.HasAction)
        {
            return;
        }

        try
        {
            stop.InvokeAction();
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, "MappingTheRealm could not stop the route");
        }
    }
}
