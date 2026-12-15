import type { Product, CartLine } from '../cart/store/cart.store';
import type { DeliveryCheck, SavedAddress } from '../addresses/AddressPicker';

export type CustomerPage = 'splash' | 'home' | 'shop' | 'cart' | 'checkout' | 'account' | 'orders' | 'history';
export type CustomerSession = { accessToken: string; userId: string; name: string; email: string; role: string };
export type DeliverySelection = { address: SavedAddress; check: DeliveryCheck };
export type OrderReplacement = { id: string; orderLineId: string; replacementProductId: string; replacementProductName: string; reason: string; status: string };
export type PublicBanner = { id: string; title: string; imageUrl: string; altText?: string | null; targetUrl?: string | null; placement: string };

export type ProductCardProps = {
  product: Product;
  quantity: number;
  onAdd: () => void;
  onUpdate: (quantity: number) => void;
};

export type CustomerPageNavigation = (page: CustomerPage) => void;
