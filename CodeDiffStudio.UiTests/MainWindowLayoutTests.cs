using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for resizing the panes and closing the window.
    /// </summary>
    [TestClass]
    public sealed class MainWindowLayoutTests
    {
        /// <summary>
        /// Verifies that File > Exit closes the window.
        /// </summary>
        [STATestMethod]
        public void ExitClosesWindow()
        {
            MainWindow window = ShowOffScreen();
            bool isClosed = false;
            window.Closed += (sender, e) => isClosed = true;

            try
            {
                window.ExitMenuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.IsTrue(isClosed);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that the splitter makes one pane wider and the other narrower, and that neither
        /// pane can be hidden, even in the smallest window.
        /// </summary>
        /// <param name="distance">How far to move the splitter. Positive moves to the right.</param>
        [STATestMethod]
        [DataRow(60)]
        [DataRow(-60)]
        [DataRow(5000)]
        [DataRow(-5000)]
        public void SplitterResizesPanesWithoutHidingThem(int distance)
        {
            MainWindow window = ShowOffScreen();

            try
            {
                double leftWidth = window.LeftFileContents.ActualWidth;
                double rightWidth = window.RightFileContents.ActualWidth;

                AutomationPeer peer =
                    UIElementAutomationPeer.CreatePeerForElement(window.PaneSplitter);
                ITransformProvider splitter = (ITransformProvider)peer;
                splitter.Move(distance, 0);
                window.UpdateLayout();

                double leftChange = window.LeftFileContents.ActualWidth - leftWidth;
                double rightChange = window.RightFileContents.ActualWidth - rightWidth;

                Assert.AreEqual(Math.Sign(distance), Math.Sign(leftChange));
                Assert.AreEqual(-leftChange, rightChange, 1);
                Assert.IsGreaterThan(100, window.LeftFileContents.ActualWidth);
                Assert.IsGreaterThan(100, window.RightFileContents.ActualWidth);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Shows a window of the smallest allowed size outside the visible screen.
        /// </summary>
        /// <returns>The window that was shown.</returns>
        private static MainWindow ShowOffScreen()
        {
            MainWindow window = new MainWindow
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -10_000,
                Top = -10_000,
                Width = 640,
                Height = 360,
                ShowActivated = false,
                ShowInTaskbar = false,
            };

            window.Show();
            window.UpdateLayout();
            return window;
        }
    }
}