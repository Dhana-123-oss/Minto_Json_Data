import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function CancellationsPanel() {
  const { data } = useManagerPanelContext();
  const { rows } = data;
  return <>
<Table rows={rows} columns={ [['id','Order'],['cancelledAt','Cancelled at'],['customerId','Customer'],['total','Order value'],['cancellationReason','Reason'],['cancelledBy','Cancelled by']]}/>
  </>;
}