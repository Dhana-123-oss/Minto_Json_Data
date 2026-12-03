import { Component, type ErrorInfo, type PropsWithChildren } from 'react';
export class ErrorBoundary extends Component<PropsWithChildren, { failed: boolean }> {
  state = { failed: false };
  static getDerivedStateFromError() { return { failed: true }; }
  componentDidCatch(error: Error, info: ErrorInfo) { console.error('Delivery partner app error', error, info); }
  render() { return this.state.failed ? <main role="alert">The delivery workspace encountered a problem. Reload to continue.</main> : this.props.children; }
}
