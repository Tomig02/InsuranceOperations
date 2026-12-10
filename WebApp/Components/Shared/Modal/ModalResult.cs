namespace WebApp.Components.Shared.Modal;

public sealed record ModalResult(bool Confirmed, Guid? EntityId = null)
{
    public static ModalResult Cancelled => new(false);

    public static ModalResult Saved(Guid id) => new(true, id);
}
