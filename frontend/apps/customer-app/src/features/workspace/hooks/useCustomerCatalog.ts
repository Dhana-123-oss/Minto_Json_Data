import { useEffect, useMemo, useState } from 'react';
import type { Product } from '../../cart/store/cart.store';
import productVisuals from '../../products/data/products.json';
import type { PublicBanner } from '../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5080/api/v1';
type CatalogProduct = { id: string; name: string; category: string; price: number; unit?: string; availableQuantity: number; imageUrls?: string[] };

export function useCustomerCatalog({ storeId, category, query, reconcile }: {
  storeId?: string;
  category: string;
  query: string;
  reconcile: (products: Product[]) => void;
}) {
  const [products, setProducts] = useState<Product[]>([]);
  const [banners, setBanners] = useState<PublicBanner[]>([]);
  const [catalogError, setCatalogError] = useState('');

  useEffect(() => {
    let active = true;
    fetch(`${API_BASE}/admin/central/public/banners`)
      .then(response => response.ok ? response.json() : [])
      .then((items: PublicBanner[]) => { if (active) setBanners(items); })
      .catch(() => { if (active) setBanners([]); });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    let active = true;
    const queryString = storeId ? `?storeId=${encodeURIComponent(storeId)}` : '';
    fetch(`${API_BASE}/commerce/products${queryString}`)
      .then(async response => {
        if (!response.ok) throw new Error('Could not load the live product catalogue. Check that the Minto API is running.');
        return response.json();
      })
      .then((items: CatalogProduct[]) => {
        if (!active) return;
        const catalog = items.map(mapCatalogProduct);
        reconcile(catalog);
        setProducts(catalog);
        setCatalogError('');
      })
      .catch(cause => { if (active) setCatalogError(cause instanceof Error ? cause.message : 'Could not load products.'); });
    return () => { active = false; };
  }, [reconcile, storeId]);

  const categories = useMemo(() => ['All', ...new Set(products.map(product => product.category))], [products]);
  const visibleProducts = useMemo(() => products.filter(product =>
    (category === 'All' || product.category === category) && product.name.toLowerCase().includes(query.toLowerCase())),
  [products, category, query]);

  return { products, banners, catalogError, categories, visibleProducts };
}

function mapCatalogProduct(item: CatalogProduct): Product {
  const visual = productVisuals.find(candidate => item.name.toLowerCase().includes(candidate.name.toLowerCase()) || candidate.name.toLowerCase().includes(item.name.toLowerCase()));
  const categoryImage = item.category.toLowerCase().includes('electronic')
    ? 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=700&q=85'
    : 'https://images.unsplash.com/photo-1542838132-92c53300491e?auto=format&fit=crop&w=700&q=85';
  return {
    id: item.id,
    name: item.name,
    category: item.category,
    price: item.price,
    unit: item.unit && item.unit !== '1 pack' ? item.unit : visual?.unit ?? '1 pack',
    image: item.imageUrls?.[0] ?? visual?.image ?? categoryImage,
    badge: item.availableQuantity > 0 ? visual?.badge ?? 'Fresh today' : 'Out of stock',
    availableQuantity: item.availableQuantity,
  };
}
