import type { PropsWithChildren } from 'react';
import { CartProvider } from '../features/cart/store/cart.store';

export function Providers({ children }: PropsWithChildren) {
  return <CartProvider>{children}</CartProvider>;
}
