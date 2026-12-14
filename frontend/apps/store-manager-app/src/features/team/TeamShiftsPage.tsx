import type { Shift, Store } from '../../types';

type TeamShiftsPageProps = {
  shifts: Shift[];
  stores: Store[];
  busy: boolean;
  onAttendance: (shift: Shift) => Promise<void>;
};

export function TeamShiftsPage({ shifts, stores, busy, onAttendance }: TeamShiftsPageProps) {
  return (
    <section className="content-panel">
      <div className="section-heading">
        <div><small>PEOPLE &amp; ATTENDANCE</small><h2>Team shifts</h2><p>Review recorded picker and store team attendance.</p></div>
      </div>
      <div className="data-table">
        <div className="data-header"><span>TEAM MEMBER</span><span>BRANCH / SHIFT</span><span>ATTENDANCE</span></div>
        {shifts.map(shift => (
          <div className="data-row" key={shift.id}>
            <b>{shift.staffId} · {shift.role}</b>
            <span>{stores.find(store => store.id === shift.storeId)?.name || shift.storeId} · {new Date(shift.startsAt).toLocaleString()}</span>
            <span className="attendance-cell">
              {shift.status}
              <button className="small-action" disabled={busy} onClick={() => void onAttendance(shift)}>
                {shift.status === 'CheckedIn' ? 'Check out' : 'Check in'}
              </button>
            </span>
          </div>
        ))}
      </div>
      {!shifts.length && <p className="empty-note">No shifts have been recorded.</p>}
    </section>
  );
}
