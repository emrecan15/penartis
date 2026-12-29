#if PENARTIS_MSIX
using Windows.ApplicationModel;
#endif

namespace penartis.Services;

internal readonly record struct SignIn(bool Enabled, bool Editable)
{
    // A null request only reads state. Windows retains control of policy and user blocks.
    internal bool ShouldChange(bool? request) => Editable && request.HasValue && request.Value != Enabled;

#if PENARTIS_MSIX
    static SignIn Read(StartupTaskState state) => new(
        state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy,
        state is StartupTaskState.Enabled or StartupTaskState.Disabled);

    public static async Task<SignIn> Packaged(bool? request)
    {
        var task = await StartupTask.GetAsync("penartisStartup");
        if (Read(task.State).ShouldChange(request))
        {
            if (request == true) return Read(await task.RequestEnableAsync());
            task.Disable();
        }
        return Read(task.State);
    }
#else
    public static Task<SignIn> Packaged(bool? request) => throw new PlatformNotSupportedException();
#endif
}
