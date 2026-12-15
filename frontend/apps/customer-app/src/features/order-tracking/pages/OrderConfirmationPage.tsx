import type { OrderReplacement } from '../../workspace/types';
import { EmptyState } from '../../workspace/components/CustomerPagePrimitives';

export function OrderConfirmationPage({ orderId, requiresOpenBoxDelivery, deliveryOtp, replacements, reviewingReplacement, message, onReview, onBack }: {
  orderId: string; requiresOpenBoxDelivery: boolean; deliveryOtp: string; replacements: OrderReplacement[];
  reviewingReplacement: string; message: string; onReview: (id: string, approved: boolean) => void; onBack: () => void;
}) {
  return <section className="empty-state"><span>🧺</span><h2>We’re on it.</h2><p>Order #{orderId} has been received. We’ll keep you updated as it makes its way to you.</p>
    {deliveryOtp && <div className="open-box-code"><small>DELIVERY VERIFICATION CODE</small><b>{deliveryOtp}</b><p>Share this code with your rider at your doorstep to confirm the delivery{requiresOpenBoxDelivery ? ' and open-box handoff' : ''}.</p></div>}
    {replacements.filter(item => item.status === 'Proposed').map(item => <div className="open-box-code" key={item.id}><small>REPLACEMENT REQUEST</small><b>{item.replacementProductName}</b><p>{item.reason}</p><button className="primary-button" disabled={!!reviewingReplacement} onClick={() => onReview(item.id, true)}>{reviewingReplacement === item.id ? 'Saving…' : 'Approve replacement'}</button><button className="plain-button" disabled={!!reviewingReplacement} onClick={() => onReview(item.id, false)}>Decline</button></div>)}
    {message && <p className="form-message" role="alert">{message}</p>}<button className="primary-button" onClick={onBack}>Back to shopping →</button>
  </section>;
}
