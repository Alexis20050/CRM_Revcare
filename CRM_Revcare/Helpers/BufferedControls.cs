#nullable enable
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Double-buffered DataGridView to eliminate scroll and rebind flicker.
/// </summary>
internal class BufferedDataGridView : DataGridView
{
    public BufferedDataGridView()
    {
        DoubleBuffered = true;
    }
}

/// <summary>
/// Double-buffered FlowLayoutPanel to eliminate toolbar and sidebar flicker.
/// </summary>
internal class BufferedFlowLayoutPanel : FlowLayoutPanel
{
    public BufferedFlowLayoutPanel()
    {
        DoubleBuffered = true;
    }
}

/// <summary>
/// Double-buffered Panel for persistent shell containers.
/// </summary>
internal class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        DoubleBuffered = true;
    }
}
