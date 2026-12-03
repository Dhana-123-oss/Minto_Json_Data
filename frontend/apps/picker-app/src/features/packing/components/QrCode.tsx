import { useEffect, useRef } from 'react';
import { BrowserQRCodeSvgWriter } from '@zxing/browser';

export function QrCode({ value, size = 190 }: { value: string; size?: number }) {
  const target = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!target.current) return;
    target.current.replaceChildren();
    if (value) new BrowserQRCodeSvgWriter().writeToDom(target.current, value, size, size);
  }, [value, size]);
  return <div ref={target} role="img" aria-label="Order pickup QR code" className="qr-render"/>;
}
