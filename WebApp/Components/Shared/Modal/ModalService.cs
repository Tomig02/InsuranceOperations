using WebApp.Models;

namespace WebApp.Components.Shared.Modal;

public sealed class ModalService
{
    private TaskCompletionSource<ModalResult>? _completion;

    public ModalType? Current { get; private set; }

    public Client? PolicyClient { get; private set; }

    public bool IsOpen => Current is not null;

    public event Action? Changed;

    public Task<ModalResult> ShowClientCreationAsync()
    {
        return Open(ModalType.ClientCreation, null);
    }

    public Task<ModalResult> ShowPolicyCreationAsync(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return Open(ModalType.PolicyCreation, client);
    }

    public void Saved(Guid id)
    {
        Close(ModalResult.Saved(id));
    }

    public void Cancel()
    {
        Close(ModalResult.Cancelled);
    }

    private Task<ModalResult> Open(ModalType type, Client? client)
    {
        if (IsOpen)
        {
            throw new InvalidOperationException("A modal is already open.");
        }

        Current = type;
        PolicyClient = client;
        _completion = new TaskCompletionSource<ModalResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Changed?.Invoke();
        return _completion.Task;
    }

    private void Close(ModalResult result)
    {
        Current = null;
        PolicyClient = null;

        Changed?.Invoke();

        _completion?.TrySetResult(result);
        _completion = null;
    }
}
