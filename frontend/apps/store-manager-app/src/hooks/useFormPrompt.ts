import { useState } from 'react';

export type FormPromptRequest = {
  title: string;
  value: string;
  resolve: (value: string | null) => void;
};

export function useFormPrompt() {
  const [request, setRequest] = useState<FormPromptRequest | null>(null);

  function ask(title: string, initial = ''): Promise<string | null> {
    return new Promise(resolve => setRequest({ title, value: initial, resolve }));
  }

  function finish(value: string | null) {
    request?.resolve(value);
    setRequest(null);
  }

  function update(value: string) {
    setRequest(current => current ? { ...current, value } : current);
  }

  return { request, ask, finish, update };
}
