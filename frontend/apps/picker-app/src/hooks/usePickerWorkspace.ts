import { useCallback, useEffect, useState } from 'react';
import { api } from '../services/api';
import type { PickerHistoryResponse, PickerItem, PickerOrder, PickerOutOfStockReport, PickerPerformance, PickerSession, PickerStore, PickerWorkspace } from '../types';
import type { QualityState } from '../features/packing/components/PackingChecklist';
import type { PickerPackage } from '../features/packing/components/PackageCreator';
import { emptyQuality } from '../features/workspace/config';
import type { OrderDetails, ReplacementProduct } from '../features/workspace/types';

export function usePickerWorkspace(session: PickerSession | null) {
  const [orders, setOrders] = useState<PickerOrder[]>([]);
  const [availableOrders, setAvailableOrders] = useState<PickerOrder[]>([]);
  const [workspace, setWorkspace] = useState<PickerWorkspace | null>(null);
  const [performance, setPerformance] = useState<PickerPerformance | null>(null);
  const [history, setHistory] = useState<PickerHistoryResponse | null>(null);
  const [historySkip, setHistorySkip] = useState(0);
  const [products, setProducts] = useState<ReplacementProduct[]>([]);
  const [reports, setReports] = useState<PickerOutOfStockReport[]>([]);
  const [stores, setStores] = useState<PickerStore[]>([]);
  const [storeId, setStoreId] = useState('');
  const [selectedId, setSelectedId] = useState('');
  const [items, setItems] = useState<PickerItem[]>([]);
  const [details, setDetails] = useState<OrderDetails | null>(null);
  const [codes, setCodes] = useState<Record<string, string>>({});
  const [quantities, setQuantities] = useState<Record<string, string>>({});
  const [quality, setQuality] = useState<QualityState>(emptyQuality);
  const [packages, setPackages] = useState<PickerPackage[]>([
    { id: crypto.randomUUID(), label: 'Bag 1', itemIds: [] },
  ]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const selected = orders.find(order => order.id === selectedId)
    || availableOrders.find(order => order.id === selectedId);
  const activeShift = workspace?.shifts.find(shift => shift.status === 'CheckedIn');
  const online = Boolean(activeShift);

  const load = useCallback(async (quiet = false) => {
    if (!session) return;
    if (!quiet) setLoading(true);

    try {
      const [queue, available, workspaceData, storeData, performanceData, historyData, replaceableProducts] = await Promise.all([
        api<PickerOrder[]>('/operations/picker/queue'),
        api<PickerOrder[]>('/operations/picker/available'),
        api<PickerWorkspace>('/features/workspace'),
        api<PickerStore[]>('/features/stores'),
        api<PickerPerformance>(`/features/performance/${session.userId}`),
        api<PickerHistoryResponse>(`/features/picker/history?skip=${historySkip}&take=25`),
        api<ReplacementProduct[]>('/features/replacement-products'),
      ]);

      setOrders(queue);
      setAvailableOrders(available);
      setWorkspace(workspaceData);
      setPerformance(performanceData);
      setHistory(historyData);
      setProducts(replaceableProducts);
      setStores(storeData);
      setStoreId(current => workspaceData.activeStoreId
        || current
        || workspaceData.shifts.find(shift => shift.status === 'CheckedIn')?.storeId
        || storeData[0]?.id
        || '');
      setSelectedId(current => queue.some(order => order.id === current)
        ? current
        : queue.find(order => order.status === 'Picking')?.id || queue[0]?.id || '');
      setError('');
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load picker workspace.');
    } finally {
      if (!quiet) setLoading(false);
    }
  }, [session, historySkip]);

  const loadDetails = useCallback(async (id: string) => {
    try {
      const [orderDetails, checklist, stockReports] = await Promise.all([
        api<OrderDetails & { order: PickerOrder }>(`/features/orders/${id}/details`),
        api<PickerItem[]>(`/features/orders/${id}/picking-checklist`),
        api<PickerOutOfStockReport[]>(`/features/orders/${id}/out-of-stock`),
      ]);
      setDetails(orderDetails);
      setItems(checklist);
      setReports(stockReports);
      setQuality({
        freshnessPassed: Boolean(orderDetails.quality?.freshnessPassed),
        damageFree: Boolean(orderDetails.quality?.damageFree),
        packingComplete: Boolean(orderDetails.quality?.packingComplete),
        confirmedWeight: orderDetails.quality?.confirmedWeight == null ? '' : String(orderDetails.quality.confirmedWeight),
        photoData: orderDetails.quality?.photoData || '',
      });
      setPackages(orderDetails.packages?.length
        ? orderDetails.packages
        : [{ id: crypto.randomUUID(), label: 'Bag 1', itemIds: [] }]);
      setQuantities(Object.fromEntries(checklist.map(item => [
        item.id,
        String(Math.max(1, item.quantity - item.picked - item.missing)),
      ])));
      setCodes({});
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not load order details.');
    }
  }, []);

  useEffect(() => {
    void load();
    if (!session) return;
    const timer = window.setInterval(() => {
      void load(true);
      if (selectedId) void loadDetails(selectedId);
    }, 15_000);
    return () => window.clearInterval(timer);
  }, [load, loadDetails, session, selectedId]);

  useEffect(() => {
    if (selectedId) {
      void loadDetails(selectedId);
    } else {
      setItems([]);
      setDetails(null);
    }
  }, [selectedId, loadDetails]);

  return {
    orders, availableOrders, workspace, performance, history, historySkip, setHistorySkip,
    products, reports, stores, storeId, setStoreId, selectedId, setSelectedId, selected,
    items, details, codes, setCodes, quantities, setQuantities, quality, setQuality,
    packages, setPackages, loading, error, setError, activeShift, online, load, loadDetails,
  };
}
