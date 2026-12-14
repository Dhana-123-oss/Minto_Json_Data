export type ModuleRow = Record<string, unknown>;

type ManagerDataTableProps = {
  rows: ModuleRow[];
  columns: [key: string, label: string][];
};

function displayDate(value: unknown) {
  return value ? new Date(String(value)).toLocaleString() : '—';
}

export function ManagerDataTable({ rows, columns }: ManagerDataTableProps) {
  const gridColumns = `repeat(${columns.length}, minmax(120px, 1fr))`;

  return (
    <div className="data-table">
      <div className="data-header" style={{ gridTemplateColumns: gridColumns }}>
        {columns.map(([, label]) => <span key={label}>{label.toUpperCase()}</span>)}
      </div>
      {rows.map((row, index) => (
        <div className="data-row" key={String(row.id || index)} style={{ gridTemplateColumns: gridColumns }}>
          {columns.map(([key]) => (
            <span key={key}>
              {key.toLowerCase().includes('at') || key.toLowerCase().includes('date')
                ? displayDate(row[key])
                : String(row[key] ?? '—')}
            </span>
          ))}
        </div>
      ))}
      {!rows.length && <p className="empty-note">No records to show.</p>}
    </div>
  );
}
