export type PickingSessionState = { storeId: string; shiftId: string | null; activeOrderId: string | null };
export const initialPickingSession: PickingSessionState = { storeId: '', shiftId: null, activeOrderId: null };
