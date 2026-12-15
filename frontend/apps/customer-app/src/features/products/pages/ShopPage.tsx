import type { ReactNode } from 'react';
import type { Product } from '../../cart/store/cart.store';
import { BannerGallery, ProductGrid, SectionTitle } from '../../workspace/components/CustomerPagePrimitives';
import type { PublicBanner } from '../../workspace/types';

export function ShopPage({ banners, categories, category, products, onSelectBanner, onCategoryChange, renderProduct }: {
  banners: PublicBanner[]; categories: string[]; category: string; products: Product[];
  onSelectBanner: (banner: PublicBanner) => void; onCategoryChange: (category: string) => void;
  renderProduct: (product: Product) => ReactNode;
}) {
  return <>
    <BannerGallery banners={banners.filter(banner => banner.placement === 'category')} onSelect={onSelectBanner} />
    <SectionTitle eyebrow="THE GOOD STUFF" title="Shop groceries" />
    <p className="subheading">Fresh finds and everyday essentials, all in one place.</p>
    <div className="filters">{categories.map(item => <button className={category === item ? 'selected' : ''} key={item} onClick={() => onCategoryChange(item)}>{item}</button>)}</div>
    <p className="muted">{products.length} fresh picks</p>
    <ProductGrid items={products} render={renderProduct} />
  </>;
}
