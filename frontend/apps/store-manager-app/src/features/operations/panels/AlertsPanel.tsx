import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function AlertsPanel() {
  const { data } = useManagerPanelContext();
  const { alerts } = data;
  return <>
<><h3>Low stock (5 units or fewer)</h3><Table rows={alerts.lowStock} columns={ [['name','Product'],['available','Available units']]}/><h3>Expiring within 30 days</h3><Table rows={alerts.expiring} columns={ [['productId','Product'],['quantity','Batch quantity'],['expiryDate','Expiry date'],['storeId','Store']]}/></>
  </>;
}