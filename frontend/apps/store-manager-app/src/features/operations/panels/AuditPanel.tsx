import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function AuditPanel() {
  const { data } = useManagerPanelContext();
  const { rows } = data;
  return <>
<Table rows={rows} columns={ [['recordType','Record type'],['actorId','Actor'],['action','Action / status'],['resource','Resource'],['createdAt','Occurred at'],['note','Details']]}/>
  </>;
}