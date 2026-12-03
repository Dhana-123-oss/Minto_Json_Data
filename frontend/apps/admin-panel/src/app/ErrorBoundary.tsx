import { Component, type ErrorInfo, type ReactNode } from 'react';

export class ErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false };
  static getDerivedStateFromError() { return { failed: true }; }
  componentDidCatch(error: Error, info: ErrorInfo) { console.error('Admin panel render error', error, info); }
  render() { return this.state.failed ? <main className="fatal"><h1>Something went wrong</h1><p>Reload the admin panel to continue.</p><button onClick={() => location.reload()}>Reload</button></main> : this.props.children; }
}
