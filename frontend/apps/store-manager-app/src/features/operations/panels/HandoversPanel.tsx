import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function HandoversPanel() {
  const { data } = useManagerPanelContext();
  const { rows } = data;
  return <>
<Table rows={rows} columns={ [['orderId','Order'],['pickerId','Picker'],['riderId','Rider'],['status','Order status'],['handoverComplete','Handover complete'],['handedOverAt','Handover time']]}/>
  </>;
}