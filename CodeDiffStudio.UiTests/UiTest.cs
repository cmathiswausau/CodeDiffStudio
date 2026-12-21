using System.Windows.Threading;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Runs asynchronous UI tests on the test's STA thread.
    /// </summary>
    internal static class UiTest
    {
        /// <summary>
        /// Runs an asynchronous test and keeps the WPF dispatcher working until it finishes. Every
        /// await in the test returns to this thread, as it would in the running app.
        /// </summary>
        /// <param name="test">The test body to run.</param>
        public static void Run(Func<Task> test)
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));

            Task testTask = test();

            DispatcherFrame frame = new DispatcherFrame();
            testTask.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
            Dispatcher.PushFrame(frame);

            testTask.GetAwaiter().GetResult();
        }
    }
}
