import { X } from 'lucide-react';
import type { AdminDialogState } from '../../app/useAdminPrompt';

type AdminInputDialogProps = {
  dialog: AdminDialogState;
  onClose: () => void;
  onSubmit: (value: string) => void;
  onValueChange: (value: string) => void;
};

export function AdminInputDialog({ dialog, onClose, onSubmit, onValueChange }: AdminInputDialogProps) {
  const isConfirm = dialog.kind === 'confirm';

  return (
    <div className="modal-backdrop admin-dialog-backdrop" onMouseDown={event => {
      if (event.target === event.currentTarget) onClose();
    }}>
      <form
        className="modal admin-prompt-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="admin-prompt-title"
        onSubmit={event => {
          event.preventDefault();
          onSubmit(isConfirm ? 'yes' : dialog.value);
        }}
      >
        <div className="modal-head">
          <div>
            <span className="eyebrow">{isConfirm ? 'CONFIRM ACTION' : 'COMPLETE THIS FIELD'}</span>
            <h2 id="admin-prompt-title">{dialog.title}</h2>
          </div>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Close">
            <X size={18} />
          </button>
        </div>

        {isConfirm ? (
          <p className="admin-dialog-copy">Please confirm whether you want to continue with this change.</p>
        ) : (
          <label className="field admin-dialog-field">
            <span>Enter a value</span>
            <input autoFocus value={dialog.value} onChange={event => onValueChange(event.target.value)} />
          </label>
        )}

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onClose}>
            {isConfirm ? 'Cancel' : 'Go back'}
          </button>
          <button type="submit" className="primary-button compact">
            {isConfirm ? 'Confirm' : 'Continue'}
          </button>
        </div>
      </form>
    </div>
  );
}
