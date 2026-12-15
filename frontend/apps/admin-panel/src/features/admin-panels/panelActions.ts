import type { Row } from '../../types';

export type PanelAction = [action: string, label: string];

export function getPanelActions(section: string, row: Row): PanelAction[] {
  switch (section) {
    case 'people': {
      const pendingKyc = String(row.kyc).toLowerCase().includes('pending');
      const pendingApplication = String(row.applicationStatus).toLowerCase() === 'submitted';
      const state = String(row.status).toLowerCase();
      if (pendingKyc && pendingApplication) return [['view rider', 'Details'], ['approve KYC', 'Approve'], ['reject KYC', 'Decline']];
      if (pendingKyc) return [['view rider', 'Details']];
      return state.includes('suspend') || state.includes('block')
        ? [['view rider', 'Details'], ['restore', 'Restore']]
        : [['view rider', 'Details'], ['suspend', 'Suspend']];
    }
    case 'customers':
      return [['view customer', 'Workspace'], ...(row.active === false
        ? [['restore customer', 'Restore access'] as PanelAction]
        : [['suspend customer', 'Suspend access'] as PanelAction])];
    case 'pricing':
      return [['set global price', 'Set global price'], ['set store price', 'Set store override'], ['remove store price', 'Clear override']];
    case 'configuration':
      return [['edit configuration', 'Edit settings']];
    case 'catalog':
      return [['stock', 'Adjust stock'], ['manage images', 'Manage images']];
    case 'cancellations':
      return [['cancel order', 'Cancel & reconcile']];
    case 'wallets':
      return [['wallet ledger', 'View ledger'], ['wallet adjustment', 'Adjust balance']];
    case 'referrals':
      return row.referredCustomerId
        ? row.status === 'Pending' ? [['reject referral', 'Reject']] : []
        : [['toggle referral code', row.status === 'Disabled' ? 'Activate code' : 'Disable code']];
    case 'banners':
      return [['edit banner', 'Edit'], ['toggle banner', row.isActive ? 'Pause' : 'Activate'], ['delete banner', 'Delete']];
    case 'support':
      return [['reply support', 'Reply']];
    case 'riderSupport':
      return String(row.status).toLowerCase() === 'resolved' ? [] : [['resolve rider issue', 'Resolve & reply']];
    case 'complaints':
      return String(row.status).toLowerCase().includes('resolv') || String(row.status).toLowerCase().includes('reject') ? [] : [['mark complaint in progress', 'Investigate'], ['resolve', 'Resolve'], ['refund', 'Refund']];
    case 'refunds':
      return row.status === 'Pending' || row.providerStatus === 'failed' || row.providerStatus === 'canceled'
        ? [['approve refund', row.providerRefundId ? 'Retry Stripe refund' : 'Approve & issue Stripe refund'],
            ...(row.providerAttemptId ? [] : [['reject refund', 'Reject'] as PanelAction])]
        : [];
    case 'finance':
      return row.settledAt ? [] : [['settle', 'Settle']];
    case 'stores':
      return [['store', 'Toggle open'], ['toggle dark store', row.isDarkStore ? 'Convert to regular' : 'Mark as dark store']];
    case 'darkstores':
      return [['edit dark store operations', 'Operations'], ['disable dark store', 'Remove dark-store mode']];
    case 'geography':
      return row.entityType === 'City'
        ? [['edit city', 'Edit city'], ['toggle city', row.isActive ? 'Deactivate' : 'Activate'], ['delete city', 'Delete']]
        : [['edit service zone', 'Edit boundary'], ['delete service zone', 'Delete zone']];
    case 'serviceability':
      return [['check serviceability', 'Check location'], ['edit service zone', 'Edit boundary'], ['delete service zone', 'Delete zone']];
    case 'pickers':
      return [['reassign staff', 'Assign store'], ['set picker incentive', 'Set incentive'], ['toggle staff', row.active ? 'Deactivate' : 'Activate']];
    case 'managers':
      return [['reassign staff', 'Assign store'], ['toggle staff', row.active ? 'Deactivate' : 'Activate']];
    case 'skus':
      return [['set sku', 'Set SKU']];
    case 'campaigns':
      return [['edit campaign', 'Edit campaign'], ['toggle campaign', row.isActive ? 'Pause' : 'Activate'], ['delete campaign', 'Delete']];
    case 'riderOffers':
      return [['edit rider offer', 'Edit offer'], ['toggle rider offer', row.isLive ? 'Pause' : 'Activate'], ['delete rider offer', 'Withdraw']];
    case 'access':
      return row.source === 'Role grant' ? [['manage permission', row.enabled ? 'Disable' : 'Enable']] : [];
    case 'payouts':
      if (row.entityType === 'Connected account') return [['start account onboarding', 'Refresh onboarding link']];
      return row.status === 'Prepared' || row.status === 'Stripe:failed' || row.status === 'Stripe:canceled'
        ? [['confirm payout', row.providerReference ? 'Retry Stripe payout' : 'Execute with Stripe']]
        : [];
    case 'payments':
      return row.method === 'Stripe' && row.reference ? [] : [['link Stripe session', 'Verify Stripe checkout']];
    case 'reconciliation':
      return [['reconcile financial record', row.reconciliation ? 'Update reconciliation' : 'Reconcile']];
    case 'orders':
      if (String(row.status).toLowerCase() === 'placed') return [['order:Picking', 'Start picking'], ['order:Cancelled', 'Cancel']];
      return String(row.status).toLowerCase() === 'readyforpickup' ? [['order:OutForDelivery', 'Dispatch']] : [];
    default:
      return [];
  }
}
