import { createRoot } from 'react-dom/client';
import { MintoApp } from './app/MintoApp';

const rootElement = document.getElementById('root');
if (!rootElement) throw new Error('The Minto application root element is missing.');

createRoot(rootElement).render(<MintoApp />);
