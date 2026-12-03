import { useEffect, useState } from 'react';
export function AssignmentTimer({ seconds = 30 }: { seconds?: number }) {
  const [remaining, setRemaining] = useState(seconds);
  useEffect(() => { setRemaining(seconds); const timer = window.setInterval(() => setRemaining(value => Math.max(0, value - 1)), 1000); return () => window.clearInterval(timer); }, [seconds]);
  return <span className="assignment-timer">Respond promptly · {remaining}s</span>;
}
