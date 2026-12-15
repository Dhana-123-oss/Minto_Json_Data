import type { RiderOrder, RiderOverview, RiderSession } from '../../types';

export type RiderTab = 'deliveries' | 'availability' | 'earnings' | 'incentives' | 'history' | 'ratings' | 'profile';

export type RiderWorkspaceData = {
  orders: RiderOrder[];
  overview: RiderOverview | null;
  selected: RiderOrder | undefined;
  selectedId: string;
  setSelectedId: (id: string) => void;
  online: boolean;
  loading: boolean;
  busy: boolean;
  error: string;
  notice: string;
  locationError?: string;
  session: RiderSession;
  load: (quiet?: boolean) => Promise<void>;
};
