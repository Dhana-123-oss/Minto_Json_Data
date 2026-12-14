import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
import { api } from '../../../services/api';
export function ShiftsPanel() {
  const { shifts,actions } = useManagerPanelContext();
  const { busy,staffId,setStaffId,role,setRole,start,setStart,end,setEnd,createShift,updateShift,attendance,act } = actions;
  return <>
<><form className="form-row" onSubmit={createShift}><input placeholder="Staff account ID" required value={staffId} onChange={e=>setStaffId(e.target.value)}/><select value={role} onChange={e=>setRole(e.target.value)}><option>Picker</option><option>Store Staff</option><option>Supervisor</option></select><input type="datetime-local" required value={start} onChange={e=>setStart(e.target.value)}/><input type="datetime-local" required value={end} onChange={e=>setEnd(e.target.value)}/><button className="primary-button" disabled={busy}>Schedule shift</button></form><Table rows={shifts as unknown as Row[]} columns={ [['staffId','Staff ID'],['role','Role'],['startsAt','Starts'],['endsAt','Ends'],['status','Status']]}/><div className="availability-actions">{shifts.map(shift=><div className="simple-row" key={shift.id}><b>{shift.staffId} · {shift.status}</b><button className="small-action" disabled={busy||shift.status!=='Scheduled'} onClick={()=>void updateShift(shift)}>Edit scheduled shift</button><button className="small-action" disabled={busy||shift.status==='CheckedOut'} onClick={()=>void attendance(shift)}>{shift.status==='CheckedIn'?'Check out':'Check in'}</button><button className="small-action danger-action" disabled={busy||shift.status!=='Scheduled'} onClick={()=>void act(()=>api(`/manager/shifts/${shift.id}`,undefined,'DELETE'),'Scheduled shift removed.')}>Delete</button></div>)}</div></>
  </>;
}