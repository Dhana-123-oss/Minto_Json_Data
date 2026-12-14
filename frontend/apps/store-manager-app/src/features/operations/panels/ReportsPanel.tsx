import { useManagerPanelContext } from '../ManagerPanelContext';
import type { ModuleRow as Row } from '../useManagerModuleData';
import { ManagerDataTable as Table } from '../components/ManagerDataTable';
export function ReportsPanel() {
  const { reportFrom,setReportFrom,reportTo,setReportTo,data,actions } = useManagerPanelContext();
  const { rows,reportMetrics,load } = data;
  const { busy } = actions;
  return <>
<><form className="form-row" onSubmit={e=>{e.preventDefault();void load()}}><label>From<input type="date" value={reportFrom} onChange={e=>setReportFrom(e.target.value)}/></label><label>To<input type="date" value={reportTo} onChange={e=>setReportTo(e.target.value)}/></label><button className="primary-button">Apply date range</button></form><div className="report-grid"><article className="report-metric"><small>Orders</small><b>{reportMetrics.totalOrders}</b></article><article className="report-metric"><small>Delivered</small><b>{reportMetrics.deliveredOrders}</b></article><article className="report-metric"><small>Revenue</small><b>{Number(reportMetrics.sales).toLocaleString('en-IN',{style:'currency',currency:'INR'})}</b></article><article className="report-metric"><small>Cancelled</small><b>{reportMetrics.cancelledOrders}</b></article></div><Table rows={rows} columns={ [['date','Date'],['orders','Orders'],['sales','Sales']]}/></>
  </>;
}