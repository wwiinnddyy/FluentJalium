using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

internal sealed class GroupBoxHeaderPresenter : ContentPresenter
{
    protected override DataTemplate? ChooseTemplate()
    {
        var selected = base.ChooseTemplate();
        return selected == null ? null : new RootTextTemplate(selected);
    }

    private sealed class RootTextTemplate : DataTemplate
    {
        private readonly DataTemplate _inner;

        public RootTextTemplate(DataTemplate inner)
        {
            _inner = inner;
            SetVisualTree(() =>
            {
                var content = _inner.LoadContent();
                return content is TextBlock or AccessText ? new Border { Child = content } : content!;
            });
        }
    }
}
