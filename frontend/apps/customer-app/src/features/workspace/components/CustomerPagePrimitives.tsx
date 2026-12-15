import type { ReactNode } from 'react';
import type { Product } from '../../cart/store/cart.store';
import type { PublicBanner } from '../types';

export function BannerGallery({ banners, onSelect }: { banners: PublicBanner[]; onSelect: (banner: PublicBanner) => void }) {
  return <div className="banner-gallery">{banners.map(banner => <button key={banner.id} type="button" onClick={() => onSelect(banner)} aria-label={banner.title}><img src={banner.imageUrl} alt={banner.altText || banner.title} /></button>)}</div>;
}

export function SectionTitle({ eyebrow, title, action, onClick }: { eyebrow: string; title: string; action?: string; onClick?: () => void }) {
  return <div className="section-title"><div><small className="kicker">{eyebrow}</small><h2>{title}</h2></div>{action && <button onClick={onClick}>{action}</button>}</div>;
}

export function ProductGrid({ items, render }: { items: Product[]; render: (product: Product) => ReactNode }) {
  return <div className="product-grid">{items.map(render)}</div>;
}

export function EmptyState({ title, text, action, onClick }: { title: string; text: string; action: string; onClick: () => void }) {
  return <section className="empty-state"><span>🧺</span><h2>{title}</h2><p>{text}</p><button className="primary-button" onClick={onClick}>{action} →</button></section>;
}
