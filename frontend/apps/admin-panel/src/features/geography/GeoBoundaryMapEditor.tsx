import { useMemo, useRef, useState } from 'react';

type Point = [number, number];
const WIDTH = 960;
const HEIGHT = 500;
const ZOOM = 13;
const TILE = 256;
const clampLatitude = (latitude: number) => Math.max(-85.05112878, Math.min(85.05112878, latitude));
function world(longitude: number, latitude: number): Point {
  const sine = Math.sin(clampLatitude(latitude) * Math.PI / 180);
  return [(longitude + 180) / 360 * 2 ** ZOOM * TILE, (0.5 - Math.log((1 + sine) / (1 - sine)) / (4 * Math.PI)) * 2 ** ZOOM * TILE];
}
function geographic(x: number, y: number): Point {
  const scale = 2 ** ZOOM * TILE;
  const longitude = x / scale * 360 - 180;
  const latitude = 180 / Math.PI * Math.atan(Math.sinh(Math.PI * (1 - 2 * y / scale)));
  return [longitude, latitude];
}
function parseBoundary(value?: string | null): Point[] {
  if (!value) return [];
  try {
    const root = JSON.parse(value);
    if (root.type !== 'Polygon' || !Array.isArray(root.coordinates?.[0])) return [];
    return root.coordinates[0].slice(0, -1).map(([longitude, latitude]: number[]) => [longitude, latitude] as Point);
  } catch { return []; }
}

export function GeoBoundaryMapEditor({ value, centerLatitude, centerLongitude, onChange }: { value?: string | null; centerLatitude: number; centerLongitude: number; onChange: (geoJson: string) => void }) {
  const svg = useRef<SVGSVGElement>(null);
  const [points, setPoints] = useState<Point[]>(() => parseBoundary(value));
  const [dragIndex, setDragIndex] = useState<number | null>(null);
  const dragged = useRef(false);
  const center = world(centerLongitude, centerLatitude);
  const left = center[0] - WIDTH / 2;
  const top = center[1] - HEIGHT / 2;
  const tiles = useMemo(() => {
    const list: { x: number; y: number; screenX: number; screenY: number }[] = [];
    for (let x = Math.floor(left / TILE); x <= Math.floor((left + WIDTH) / TILE); x++)
      for (let y = Math.floor(top / TILE); y <= Math.floor((top + HEIGHT) / TILE); y++)
        list.push({ x: (x % 2 ** ZOOM + 2 ** ZOOM) % 2 ** ZOOM, y, screenX: x * TILE - left, screenY: y * TILE - top });
    return list;
  }, [left, top]);
  const project = ([longitude, latitude]: Point): Point => { const tilePoint = world(longitude, latitude); return [tilePoint[0] - left, tilePoint[1] - top]; };
  const unproject = (x: number, y: number): Point => geographic(left + x, top + y);
  const emit = (next: Point[]) => { setPoints(next); if (next.length >= 3) { const ring = [...next, next[0]]; onChange(JSON.stringify({ type: 'Polygon', coordinates: [ring] })); } else onChange(''); };
  const pointFromEvent = (event: { clientX: number; clientY: number }): Point => {
    const bounds = svg.current!.getBoundingClientRect();
    const x = (event.clientX - bounds.left) * WIDTH / bounds.width;
    const y = (event.clientY - bounds.top) * HEIGHT / bounds.height;
    return unproject(x, y);
  };
  return <div className="geo-map-editor">
    <div className="geo-map-help"><b>Service boundary</b><span>Click the map to add vertices. Drag a point to adjust it. A minimum of three points is required.</span><button type="button" className="secondary-button" onClick={() => emit([])}>Clear boundary</button></div>
    <svg ref={svg} viewBox={`0 0 ${WIDTH} ${HEIGHT}`} role="application" aria-label="Service zone boundary map" onClick={event => { if (dragged.current) { dragged.current = false; return; } const [longitude, latitude] = pointFromEvent(event); emit([...points, [Number(longitude.toFixed(6)), Number(latitude.toFixed(6))]]); }} onPointerMove={event => { if (dragIndex === null) return; dragged.current = true; const [longitude, latitude] = pointFromEvent(event); const next = points.map((point, index) => index === dragIndex ? [Number(longitude.toFixed(6)), Number(latitude.toFixed(6))] as Point : point); emit(next); }} onPointerUp={() => setDragIndex(null)} onPointerLeave={() => setDragIndex(null)}>
      <rect width={WIDTH} height={HEIGHT} fill="#e7eee8"/>
      {tiles.filter(tile => tile.y >= 0 && tile.y < 2 ** ZOOM).map(tile => <image key={`${tile.x}-${tile.y}-${tile.screenX}-${tile.screenY}`} href={`https://tile.openstreetmap.org/${ZOOM}/${tile.x}/${tile.y}.png`} x={tile.screenX} y={tile.screenY} width={TILE} height={TILE}/>)}
      {points.length >= 2 && <polygon points={points.map(point => project(point).join(',')).join(' ')} fill="#2b8b5b55" stroke="#176b4a" strokeWidth="3"/>}
      {points.map((point, index) => { const [x, y] = project(point); return <circle key={index} cx={x} cy={y} r="9" fill="#176b4a" stroke="white" strokeWidth="3" style={{ cursor: 'move', touchAction: 'none' }} onPointerDown={event => { event.stopPropagation(); (event.target as SVGCircleElement).setPointerCapture(event.pointerId); setDragIndex(index); }} onClick={event => event.stopPropagation()}/>; })}
      <circle cx={WIDTH / 2} cy={HEIGHT / 2} r="5" fill="#d66f47" stroke="white" strokeWidth="2"/>
    </svg>
    <div className="geo-map-attribution">Map data © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap contributors</a> · Zoom 13</div>
    <div className="geo-vertex-list">{points.map((point, index) => <span key={index}>Point {index + 1}: {point[1].toFixed(6)}, {point[0].toFixed(6)} <button type="button" aria-label={`Remove point ${index + 1}`} onClick={() => emit(points.filter((_, pointIndex) => pointIndex !== index))}>×</button></span>)}</div>
  </div>;
}
