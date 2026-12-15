import { createContext, useCallback, useContext, useEffect, useMemo, useState, type PropsWithChildren } from 'react';

export type Product = { id: string; name: string; category: string; price: number; unit: string; image: string; badge: string; availableQuantity: number };
export type CartLine = { product: Product; quantity: number };
type CartState = {
  cart: CartLine[];
  count: number;
  subtotal: number;
  add: (product: Product) => void;
  addMany: (items: Array<{ product: Product; quantity: number }>) => void;
  update: (id: string, quantity: number) => void;
  reconcile: (products: Product[]) => void;
  clear: () => void;
};

const CartContext = createContext<CartState | null>(null);

export function CartProvider({ children }: PropsWithChildren) {
  const [cart, setCart] = useState<CartLine[]>(() => {
    try { return JSON.parse(localStorage.getItem('minto_customer_cart') || '[]'); }
    catch { return []; }
  });
  useEffect(() => { localStorage.setItem('minto_customer_cart', JSON.stringify(cart)); }, [cart]);
  const reconcile = useCallback((products: Product[]) => setCart((current) => {
    if (!products.length || !current.length) return current;
    const normalize = (value: string) => value.toLocaleLowerCase().replace(/[^a-z0-9]/g, '');
    let changed = false;
    const next = current.map((line) => {
      const normalizedName = normalize(line.product.name);
      const match = products.find((product) => product.id === line.product.id)
        ?? products.find((product) => normalize(product.name) === normalizedName);
      if (!match) return line;
      if (match.id !== line.product.id || match.price !== line.product.price || match.availableQuantity !== line.product.availableQuantity) changed = true;
      return match === line.product ? line : { ...line, product: match };
    });
    return changed ? next : current;
  }), []);

  const value = useMemo<CartState>(() => ({
    cart,
    count: cart.reduce((total, line) => total + line.quantity, 0),
    subtotal: cart.reduce((total, line) => total + line.product.price * line.quantity, 0),
    add: (product) => setCart((current) => {
      const existing = current.find((line) => line.product.id === product.id);
      return existing
        ? current.map((line) => line.product.id === product.id ? { ...line, quantity: line.quantity + 1 } : line)
        : [...current, { product, quantity: 1 }];
    }),
    addMany: (items) => setCart((current) => {
      const next = [...current];
      for (const { product, quantity } of items) {
        if (quantity < 1 || product.availableQuantity < 1) continue;
        const index = next.findIndex((line) => line.product.id === product.id);
        if (index < 0) next.push({ product, quantity: Math.min(quantity, product.availableQuantity) });
        else next[index] = { product, quantity: Math.min(product.availableQuantity, next[index].quantity + quantity) };
      }
      return next;
    }),
    update: (id, quantity) => setCart((current) => quantity < 1
      ? current.filter((line) => line.product.id !== id)
      : current.map((line) => line.product.id === id ? { ...line, quantity } : line)),
    reconcile,
    clear: () => setCart([]),
  }), [cart, reconcile]);

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCustomerCart() {
  const value = useContext(CartContext);
  if (!value) throw new Error('useCustomerCart must be used within CartProvider');
  return value;
}

