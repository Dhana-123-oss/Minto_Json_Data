import type { ProductCardProps } from '../../workspace/types';

export function CustomerProductCard({ product, quantity, onAdd, onUpdate, onDetails }: ProductCardProps & { onDetails?: () => void }) {
  return (
    <article className="product-card">
      <button type="button" className="product-photo product-photo-button" onClick={onDetails} aria-label={`View ${product.name} details`}><img src={product.image} alt={product.name} /><span>{product.badge}</span></button>
      <small>{product.category} · {product.unit}</small>
      <h3>{product.name}</h3>
      <div className="product-buy"><b>₹{product.price}</b>
        {product.availableQuantity < 1 ? <button className="add-button" disabled>Unavailable</button>
          : quantity > 0 ? <div className="product-quantity" aria-label={`${quantity} ${product.name} in basket`}>
            <button aria-label={`Remove one ${product.name}`} onClick={() => onUpdate(quantity - 1)}>−</button>
            <b>{quantity}</b>
            <button aria-label={`Add one ${product.name}`} disabled={quantity >= product.availableQuantity} onClick={onAdd}>＋</button>
          </div> : <button className="add-button" onClick={onAdd}>＋ Add</button>}
      </div>
    </article>
  );
}
