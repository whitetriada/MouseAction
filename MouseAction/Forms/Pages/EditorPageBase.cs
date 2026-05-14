using MouseAction.Models;

namespace MouseAction.Forms.Pages;

public abstract class EditorPageBase : UserControl
{
    public event EventHandler<string>? ContentChanged;

    public abstract string PageTitle { get; }

    public abstract string PageSubtitle { get; }

    public virtual void BindData(AppConfiguration configuration, string configPath)
    {
    }

    protected void NotifyContentChanged(string message)
    {
        ContentChanged?.Invoke(this, message);
    }
}
