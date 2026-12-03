import type { RiderOrder } from '../types';
export type ActiveDeliveryState = { order: RiderOrder | null };
export const initialActiveDeliveryState: ActiveDeliveryState = { order: null };
