import { useEffect, useRef, useState } from 'react';
import { BrowserMultiFormatReader } from '@zxing/browser';

export function CameraScanner({ onDetected, onClose }: { onDetected: (code: string) => void; onClose: () => void }) {
  const video = useRef<HTMLVideoElement>(null);
  const [status, setStatus] = useState('Starting camera…');

  useEffect(() => {
    let active = true;
    let stopScanner: (() => void) | undefined;
    const reader = new BrowserMultiFormatReader();

    if (!navigator.mediaDevices?.getUserMedia) {
      setStatus('Camera access requires a secure page. Open this app at localhost or HTTPS.');
      return;
    }

    void reader.decodeFromVideoDevice(undefined, video.current ?? undefined, (result, _error, controls) => {
      if (!active) return;
      if (result) {
        controls.stop();
        onDetected(result.getText());
        onClose();
      }
    }).then(controls => {
      if (!active) controls.stop();
      else {
        stopScanner = () => controls.stop();
        setStatus('Point the camera at the product barcode.');
      }
    }).catch(cause => {
      if (!active) return;
      const name = cause instanceof Error ? cause.name : '';
      setStatus(name === 'NotAllowedError'
        ? 'Camera permission was blocked. Allow camera access in the browser, then reopen the scanner.'
        : 'Could not start the camera. Check that a camera is connected and not being used by another app.');
    });

    return () => {
      active = false;
      stopScanner?.();
    };
  }, [onDetected, onClose]);

  return <div className="scanner-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}>
    <section className="scanner-dialog" role="dialog" aria-modal="true" aria-label="Scan product barcode">
      <header><b>Scan product barcode</b><button type="button" onClick={onClose} aria-label="Close scanner">×</button></header>
      <div className="scanner-frame"><video ref={video} playsInline muted autoPlay /></div>
      <p className="scan-status" role={status.includes('Point') || status.includes('Starting') ? 'status' : 'alert'}>{status}</p>
      <small className="scanner-help">Hold the barcode steady inside the guide. The scan fills the item code automatically.</small>
    </section>
  </div>;
}
