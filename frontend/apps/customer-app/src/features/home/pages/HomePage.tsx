import type { ReactNode } from 'react';
import type { Product } from '../../cart/store/cart.store';
import { BannerGallery, ProductGrid, SectionTitle } from '../../workspace/components/CustomerPagePrimitives';
import type { PublicBanner } from '../../workspace/types';

export function HomePage({ banners, products, onSelectBanner, onShop, onSelectCategory, renderProduct }: {
  banners: PublicBanner[]; products: Product[]; onSelectBanner: (banner: PublicBanner) => void;
  onShop: () => void; onSelectCategory: (category: string) => void;
  renderProduct: (product: Product) => ReactNode;
}) {
  const categories = [['🥬', 'Fresh produce'], ['🥛', 'Dairy & eggs'], ['🍞', 'Bakery'], ['🍌', 'Fruits']];
  return <>
    <BannerGallery banners={banners.filter(banner => banner.placement === 'home' || banner.placement === 'campaign')} onSelect={onSelectBanner} />
    <section className="hero"><div><small className="kicker">YOUR NEIGHBOURHOOD MARKET</small><h1>Everyday fresh.<br /><em>Everyday easy.</em></h1><p>Farm-picked produce and daily essentials, at your door in minutes.</p><button className="primary-button" onClick={onShop}>Shop fresh picks&nbsp; →</button><div className="proof">★ 4.8 rated locally　 ✓ Freshness guaranteed</div></div><div className="hero-art"><div className="hero-circle" /><i>🥑</i><i>🍅</i><i>🥕</i><i>🍋</i><i>🥬</i><b>FRESH<br />DAILY</b></div><aside>⚡ <span><strong>Fast, local delivery</strong><small>From a store near you</small></span></aside></section>
    <section className="benefits"><span>🚲　Quick delivery</span><span>🌱　Fresh every day</span><span>♡　Local favourites</span><span>₹　Fair prices</span></section>
    <SectionTitle eyebrow="A LITTLE BIT OF EVERYTHING" title="Shop by category" action="Browse all →" onClick={onShop} />
    <div className="category-cards">{categories.map(([icon, name]) => <button key={name} onClick={() => onSelectCategory(name)}><i>{icon}</i><b>{name}</b><small>Explore favourites ↗</small></button>)}</div>
    <SectionTitle eyebrow="GOOD THINGS, PICKED FOR YOU" title="Today’s fresh picks" action="See everything →" onClick={onShop} />
    <ProductGrid items={products.slice(0, 4)} render={renderProduct} />
  </>;
}
