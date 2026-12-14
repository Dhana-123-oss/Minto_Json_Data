import type { ComponentType } from 'react';
import { useManagerPanelContext } from '../ManagerPanelContext';
import { OrdersPanel } from './OrdersPanel';
import { PackingPanel } from './PackingPanel';
import { HandoversPanel } from './HandoversPanel';
import { PartnersPanel } from './PartnersPanel';
import { ReceivingPanel } from './ReceivingPanel';
import { AlertsPanel } from './AlertsPanel';
import { BatchesPanel } from './BatchesPanel';
import { PricingPanel } from './PricingPanel';
import { CapacityPanel } from './CapacityPanel';
import { AuditPanel } from './AuditPanel';
import { AvailabilityPanel } from './AvailabilityPanel';
import { StaffPanel } from './StaffPanel';
import { ShiftsPanel } from './ShiftsPanel';
import { ReportsPanel } from './ReportsPanel';
import { CancellationsPanel } from './CancellationsPanel';
import { SlaPanel } from './SlaPanel';
import { DamagedProductsPanel } from './DamagedProductsPanel';

const panels: Record<string, ComponentType> = {
  orders: OrdersPanel,
  packing: PackingPanel,
  handovers: HandoversPanel,
  partners: PartnersPanel,
  receiving: ReceivingPanel,
  alerts: AlertsPanel,
  batches: BatchesPanel,
  pricing: PricingPanel,
  capacity: CapacityPanel,
  audit: AuditPanel,
  availability: AvailabilityPanel,
  staff: StaffPanel,
  shifts: ShiftsPanel,
  reports: ReportsPanel,
  cancellations: CancellationsPanel,
  sla: SlaPanel,
  damaged: DamagedProductsPanel,
};

export function ManagerPanels() {
  const { module } = useManagerPanelContext();
  const Panel = panels[module];
  return Panel ? <Panel /> : null;
}
