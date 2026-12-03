export function Breadcrumb({items}:{items:string[]}){return <div className="breadcrumb">{items.join('  /  ')}</div>}
