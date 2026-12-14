import type { PickerPackage, PickerReplacement, PickerStore } from '../../types';

export type PickerTab = 'orders' | 'shift' | 'performance' | 'history' | 'profile';

export type ReplacementProduct = {
  id: string;
  name: string;
  unit: string;
  available: number;
};

export type OrderDetails = {
  quality?: {
    freshnessPassed: boolean;
    damageFree: boolean;
    packingComplete: boolean;
    confirmedWeight: number | null;
    photoData: string | null;
  };
  handover?: { riderId: string };
  packages?: PickerPackage[];
  rider?: { id: string; name: string; phone: string } | null;
  replacements: PickerReplacement[];
  timeline: { id: string; status: string; occurredAt: string }[];
};

export type PickerWorkspaceStore = PickerStore;
