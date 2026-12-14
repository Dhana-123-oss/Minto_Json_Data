import { CircleAlert } from 'lucide-react';

type ErrorBannerProps = {
  message: string;
};

export function ErrorBanner({ message }: ErrorBannerProps) {
  return (
    <div className="error-banner">
      <CircleAlert size={16} />
      <span>{message}</span>
    </div>
  );
}
