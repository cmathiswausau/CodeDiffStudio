using System.Runtime.InteropServices;
using System.Windows;

namespace CodeDiffStudio
{
    /// <summary>
    /// Checks whether a position is on a connected monitor.
    /// </summary>
    internal static class ScreenPosition
    {
        /// <summary>
        /// Determines whether any connected monitor shows a position.
        /// </summary>
        /// <param name="left">The distance from the left edge of the main monitor.</param>
        /// <param name="top">The distance from the top edge of the main monitor.</param>
        /// <param name="scale">The Windows display scale, such as 1.5 for 150%.</param>
        /// <returns>
        /// <see langword="true" /> when a monitor shows the position; otherwise, <see
        /// langword="false" />.
        /// </returns>
        internal static bool IsOnMonitor(double left, double top, DpiScale scale)
        {
            // WPF positions ignore the display scale, but Windows wants real screen pixels.
            ScreenPoint point = new ScreenPoint
            {
                X = (int)(left * scale.DpiScaleX),
                Y = (int)(top * scale.DpiScaleY),
            };

            // With 0, Windows answers zero when no monitor shows the point.
            return MonitorFromPoint(point, 0) != 0;
        }

        /// <summary>
        /// Asks Windows which monitor shows a point.
        /// </summary>
        /// <param name="point">The point in screen pixels.</param>
        /// <param name="flags">What to answer when no monitor shows the point.</param>
        /// <returns>The monitor's handle, or zero for none.</returns>
        [DllImport("user32.dll")]
        private static extern nint MonitorFromPoint(ScreenPoint point, uint flags);

        /// <summary>
        /// Contains a point in the layout Windows expects.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct ScreenPoint
        {
            /// <summary>
            /// The distance from the left edge of the main monitor.
            /// </summary>
            public int X;

            /// <summary>
            /// The distance from the top edge of the main monitor.
            /// </summary>
            public int Y;
        }
    }
}
