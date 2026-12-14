import { X } from 'lucide-react';
import type { FormPromptRequest } from '../../hooks/useFormPrompt';

type FormPromptDialogProps = {
  request: FormPromptRequest;
  onClose: () => void;
  onSubmit: (value: string) => void;
  onChange: (value: string) => void;
};

export function FormPromptDialog({ request, onClose, onSubmit, onChange }: FormPromptDialogProps) {
  return (
    <div className="modal-backdrop manager-prompt-backdrop" onMouseDown={event => {
      if (event.target === event.currentTarget) onClose();
    }}>
      <form className="manager-prompt" role="dialog" aria-modal="true" onSubmit={event => {
        event.preventDefault();
        onSubmit(request.value);
      }}>
        <div className="manager-prompt-heading">
          <div>
            <small>STORE OPERATIONS</small>
            <h2>{request.title}</h2>
          </div>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Close">
            <X size={18} />
          </button>
        </div>
        <label className="manager-prompt-field">
          <span>Enter a value</span>
          <input autoFocus value={request.value} onChange={event => onChange(event.target.value)} />
        </label>
        <div className="manager-prompt-actions">
          <button type="button" className="outline-button" onClick={onClose}>Cancel</button>
          <button type="submit" className="primary-button">Continue</button>
        </div>
      </form>
    </div>
  );
}
