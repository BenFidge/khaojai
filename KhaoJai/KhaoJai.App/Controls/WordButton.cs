using KhaoJai.Core;

namespace KhaoJai.App;

public sealed class WordButton : Button
{
    public static readonly BindableProperty CurrentProperty = BindableProperty.Create(
        nameof(Current), typeof(Word), typeof(WordButton),
        propertyChanged: (bindable, _, _) => ((WordButton)bindable).UpdateSelection());

    public Word? Current
    {
        get => (Word?)GetValue(CurrentProperty);
        set => SetValue(CurrentProperty, value);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (BindingContext is not Word word) return;
        bool selected = word == Current;
        BorderWidth = selected ? 2 : 0;
        SetDynamicResource(BorderColorProperty, "Orchid");
        SetDynamicResource(BackgroundColorProperty, selected ? "Lavender" : "Sheet");
        SetDynamicResource(TextColorProperty, "Ink");
        SemanticProperties.SetDescription(this, selected ? $"{word.Thai}, selected" : word.Thai);
    }
}
