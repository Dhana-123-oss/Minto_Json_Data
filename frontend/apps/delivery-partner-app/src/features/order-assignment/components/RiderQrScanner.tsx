import { useEffect, useRef, useState } from 'react';
import { BrowserMultiFormatReader } from '@zxing/browser';

export function RiderQrScanner({ onDetected, onClose, onDevelopmentCode }: { onDetected: (value: string) => void; onClose: () => void; onDevelopmentCode?: (code: string) => void }) {
  const video = useRef<HTMLVideoElement>(null);
  const callbacks = useRef({ onDetected, onClose, onDevelopmentCode });
  callbacks.current = { onDetected, onClose, onDevelopmentCode };
  const [status, setStatus] = useState('Starting camera…');
  const [developmentCode, setDevelopmentCode] = useState('');
  useEffect(() => {
    let active = true;
    let stop: (() => void) | undefined;
    const reader = new BrowserMultiFormatReader();
    if (!navigator.mediaDevices?.getUserMedia) { setStatus('Camera scanning requires localhost or HTTPS.'); return; }
    void reader.decodeFromVideoDevice(undefined, video.current ?? undefined, (result, _error, controls) => {
      if (!active || !result) return;
      controls.stop(); callbacks.current.onDetected(result.getText()); callbacks.current.onClose();
    }).then(controls => { if (!active) controls.stop(); else { stop = () => controls.stop(); setStatus('Hold the QR inside the frame.'); } })
      .catch(cause => { if (active) setStatus(cause instanceof Error && cause.name === 'NotAllowedError' ? 'Allow camera access, then open the scanner again.' : 'Could not start the camera. Check the camera connection.'); });
    return () => { active = false; stop?.(); };
  }, []);
  return <div className="scanner-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><section className="scanner-dialog" role="dialog" aria-modal="true" aria-label="Scan Minto QR"><header><b>Scan Minto QR</b><button type="button" onClick={onClose} aria-label="Close scanner">×</button></header><div className="scanner-frame"><video ref={video} playsInline muted autoPlay/></div><p className="scan-status" role={status.includes('frame') || status.includes('Starting') ? 'status' : 'alert'}>{status}</p>{onDevelopmentCode && <form className="development-code-form" onSubmit={event => { event.preventDefault(); callbacks.current.onDevelopmentCode?.(developmentCode); }}><label>Local development code<input type="text" inputMode="numeric" pattern="[0-9]{6}" maxLength={6} value={developmentCode} onChange={event => setDevelopmentCode(event.target.value.replace(/\D/g, '').slice(0, 6))} placeholder="Enter 123456"/></label><button className="button-primary" disabled={developmentCode.length !== 6}>Get next ready order</button></form>}<small className="scanner-help">{onDevelopmentCode ? 'Camera unavailable? Enter 123456 in local development to get the next ready order.' : 'Scan the package QR to verify your assigned order at pickup.'}</small></section></div>;
}
