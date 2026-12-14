import { useState } from 'react';

export type AdminDialogState = {
  kind: 'input' | 'confirm';
  title: string;
  value: string;
  resolve: (value: string | null) => void;
};

export function useAdminPrompt() {
  const [dialog, setDialog] = useState<AdminDialogState | null>(null);

  function askInput(title: string, initial = ''): Promise<string | null> {
    return new Promise(resolve => setDialog({ kind: 'input', title, value: initial, resolve }));
  }

  function askConfirm(title: string): Promise<boolean> {
    return new Promise(resolve => setDialog({
      kind: 'confirm',
      title,
      value: '',
      resolve: value => resolve(value !== null),
    }));
  }

  function finish(value: string | null) {
    dialog?.resolve(value);
    setDialog(null);
  }

  function updateValue(value: string) {
    setDialog(current => current ? { ...current, value } : current);
  }

  return { dialog, askInput, askConfirm, finish, updateValue };
}
