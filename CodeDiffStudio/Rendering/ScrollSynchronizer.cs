using System.Windows.Controls.Primitives;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Keeps two editors at the same vertical scroll position.
    /// </summary>
    internal class ScrollSynchronizer
    {
        /// <summary>
        /// The left editor's view.
        /// </summary>
        private readonly TextView leftView;

        /// <summary>
        /// The right editor's view.
        /// </summary>
        private readonly TextView rightView;

        /// <summary>
        /// Indicates whether this class is moving a view, so that move isn't treated as a new scroll.
        /// </summary>
        private bool isAligning;

        /// <summary>
        /// Indicates whether the views scroll together.
        /// </summary>
        private bool isEnabled = true;

        /// <summary>
        /// The view that scrolled most recently. The other view follows it.
        /// </summary>
        private TextView lastScrolledView;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScrollSynchronizer" /> class.
        /// </summary>
        /// <param name="leftView">The left editor's view.</param>
        /// <param name="rightView">The right editor's view.</param>
        internal ScrollSynchronizer(TextView leftView, TextView rightView)
        {
            this.leftView = leftView;
            this.rightView = rightView;
            this.lastScrolledView = leftView;

            this.leftView.ScrollOffsetChanged += this.TextView_ScrollOffsetChanged;
            this.rightView.ScrollOffsetChanged += this.TextView_ScrollOffsetChanged;
        }

        /// <summary>
        /// Gets or sets a value indicating whether the views scroll together. Turning this on lines
        /// the views up again.
        /// </summary>
        internal bool IsEnabled
        {
            get
            {
                return this.isEnabled;
            }

            set
            {
                this.isEnabled = value;
                this.AlignViews();
            }
        }

        /// <summary>
        /// Moves the other view to the position of the view that scrolled most recently.
        /// </summary>
        internal void AlignViews()
        {
            if (!this.isEnabled || this.isAligning)
            {
                return;
            }

            TextView otherView = this.lastScrolledView == this.leftView
                ? this.rightView
                : this.leftView;

            // Stop at the end of the other view, in case it is shorter.
            double furthestDown = Math.Max(0, otherView.DocumentHeight - otherView.ActualHeight);
            double verticalOffset = Math.Min(this.lastScrolledView.VerticalOffset, furthestDown);

            // A view scrolls sideways only as far as its longest visible line. When this view has
            // reached that point, it must not pull the other view back from a longer line.
            double horizontalOffset = this.lastScrolledView.HorizontalOffset;
            if (horizontalOffset >= GetFurthestRight(this.lastScrolledView))
            {
                horizontalOffset = Math.Max(horizontalOffset, otherView.HorizontalOffset);
            }

            horizontalOffset = Math.Min(horizontalOffset, GetFurthestRight(otherView));

            this.isAligning = true;
            IScrollInfo scrollInfo = otherView;
            scrollInfo.SetVerticalOffset(verticalOffset);
            scrollInfo.SetHorizontalOffset(horizontalOffset);
            this.isAligning = false;

            // The scroll bars only notice moves that they started, so tell them about this one.
            scrollInfo.ScrollOwner?.InvalidateScrollInfo();
        }

        /// <summary>
        /// Gets how far a view can scroll to the right with the lines it shows now.
        /// </summary>
        /// <param name="view">The view to measure.</param>
        /// <returns>The furthest horizontal offset.</returns>
        private static double GetFurthestRight(IScrollInfo view)
        {
            return Math.Max(0, view.ExtentWidth - view.ViewportWidth);
        }

        /// <summary>
        /// Moves the other view after one view scrolls.
        /// </summary>
        /// <param name="sender">The view that scrolled.</param>
        /// <param name="e">The event data.</param>
        private void TextView_ScrollOffsetChanged(object? sender, EventArgs e)
        {
            if (!this.isAligning && sender is TextView scrolledView)
            {
                this.lastScrolledView = scrolledView;
                this.AlignViews();
            }
        }
    }
}
