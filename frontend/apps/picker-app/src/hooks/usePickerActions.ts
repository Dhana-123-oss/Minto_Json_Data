import { useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../services/api';
import type { PickerItem, PickerOrder } from '../types';
import type { QualityState } from '../features/packing/components/PackingChecklist';
import type { PickerPackage } from '../features/packing/components/PackageCreator';
import { orderTransitions } from '../features/workspace/config';
import type { OrderDetails } from '../features/workspace/types';

type PickerActionsOptions = {
  selected?: PickerOrder;
  selectedId: string;
  online: boolean;
  storeId: string;
  items: PickerItem[];
  details: OrderDetails | null;
  codes: Record<string, string>;
  quantities: Record<string, string>;
  quality: QualityState;
  packages: PickerPackage[];
  load: (quiet?: boolean) => Promise<void>;
  loadDetails: (id: string) => Promise<void>;
  setError: (message: string) => void;
};

export function usePickerActions({
  selected,
  selectedId,
  online,
  storeId,
  items,
  details,
  codes,
  quantities,
  quality,
  packages,
  load,
  loadDetails,
  setError,
}: PickerActionsOptions) {
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [issue, setIssue] = useState('');

  async function run(action: () => Promise<unknown>, success: string) {
    if (busy) return;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await action();
      setNotice(success);
      await load(true);
      if (selectedId) await loadDetails(selectedId);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Action could not be completed.');
    } finally {
      setBusy(false);
    }
  }

  async function toggleShift() {
    await run(
      () => api('/features/pickers/me/availability', { online: !online, storeId }),
      online ? 'Shift ended.' : 'Shift started.',
    );
  }

  async function advance() {
    if (!selected) return;
    const status = orderTransitions[selected.status];
    if (!status) return;
    if (!online) {
      setError('Check in to your store before changing an order.');
      return;
    }
    if (status === 'Picked' && items.some(item => item.picked + item.missing < item.quantity)) {
      setError('Verify each item or report its unavailable quantity before finishing the pick.');
      return;
    }
    if (status === 'ReadyForPickup' && !details?.quality?.packingComplete) {
      setError('Save all packing quality checks before marking ready.');
      return;
    }

    await run(
      () => api(`/operations/picker/orders/${selected.id}/transition`, { status }),
      status === 'ReadyForPickup' ? 'Order is ready for rider pickup.' : `Order moved to ${status}.`,
    );
  }

  async function verifyItem(item: PickerItem) {
    if (!selected) return;
    const quantity = Number(quantities[item.id]);
    await run(
      () => api(`/features/orders/${selected.id}/pick-items/${item.id}`, { barcode: codes[item.id], quantity }),
      `${item.productName} verified.`,
    );
  }

  async function saveQuality() {
    if (!selected) return;
    const confirmedWeight = quality.confirmedWeight ? Number(quality.confirmedWeight) : null;
    await run(
      () => api(`/features/orders/${selected.id}/quality-check`, { ...quality, confirmedWeight }),
      'Packing quality check saved.',
    );
  }

  async function savePackages() {
    if (!selected) return;
    await run(() => api(`/features/orders/${selected.id}/packages`, { packages }, 'PUT'), 'Package assignments saved.');
  }

  async function recordHandover(riderId: string, code: string) {
    if (!selected) return;
    await run(
      () => api(`/features/orders/${selected.id}/handover`, { riderId, pickupOtp: code }),
      'Rider verified and package handover recorded.',
    );
  }

  async function claimOrder(id: string) {
    await run(() => api(`/operations/picker/orders/${id}/claim`, {}), 'Order assigned to your picking queue.');
  }

  async function rejectOrder(id: string, reason: string) {
    await run(() => api(`/operations/picker/orders/${id}/reject`, { reason }), 'Order declined and returned to the store queue.');
  }

  async function reportOutOfStock(item: PickerItem, missingQuantity: number, note: string) {
    if (!selected) return;
    await run(
      () => api(`/features/orders/${selected.id}/out-of-stock`, { orderLineId: item.id, missingQuantity, note }),
      'Out-of-stock report sent to the store team.',
    );
  }

  async function suggestReplacement(item: PickerItem, replacementProductId: string, reason: string) {
    if (!selected) return;
    await run(
      () => api(`/features/orders/${selected.id}/replacements`, { orderLineId: item.id, replacementProductId, reason }),
      'Replacement sent to the customer for approval.',
    );
  }

  function reportIssue(event: FormEvent) {
    event.preventDefault();
    setNotice('Please contact your store manager. Picker support requests are not connected to a service yet.');
    setIssue('');
  }

  return {
    busy, notice, setNotice, issue, setIssue, toggleShift, advance, verifyItem,
    saveQuality, savePackages, recordHandover, claimOrder, rejectOrder, reportOutOfStock,
    suggestReplacement, reportIssue,
  };
}
