import { createContext, useContext } from 'react';
import type { ReactNode } from 'react';
import type { Product, PurchaseOrder, Shift, Store } from '../../types';
import type { useFormPrompt } from '../../hooks/useFormPrompt';
import type { useManagerModuleActions } from './useManagerModuleActions';
import type { useManagerModuleData } from './useManagerModuleData';

type PanelContextValue = {
  module: string;
  storeId: string;
  stores: Store[];
  products: Product[];
  purchaseOrders: PurchaseOrder[];
  shifts: Shift[];
  reportFrom: string;
  setReportFrom: (value: string) => void;
  reportTo: string;
  setReportTo: (value: string) => void;
  data: ReturnType<typeof useManagerModuleData>;
  actions: ReturnType<typeof useManagerModuleActions>;
  prompt: ReturnType<typeof useFormPrompt>;
};

const ManagerPanelContext = createContext<PanelContextValue | null>(null);

export function ManagerPanelProvider({ value, children }: { value: PanelContextValue; children: ReactNode }) {
  return <ManagerPanelContext.Provider value={value}>{children}</ManagerPanelContext.Provider>;
}

export function useManagerPanelContext() {
  const context = useContext(ManagerPanelContext);
  if (!context) throw new Error('Manager panel components must be rendered inside ManagerPanelProvider.');
  return context;
}
