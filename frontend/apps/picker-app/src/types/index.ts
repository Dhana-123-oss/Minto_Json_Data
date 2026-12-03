export type PickerSession = { accessToken: string; userId: string; name: string; role: string };
export type PickerOrder = { id: string; status: string; address: string; total: number; paymentMethod: string; priority?: boolean; riderId?: string; pickupCode?: string; createdAt: string; lines: { productId: string; productName: string; quantity: number; unitPrice: number }[] };
export type PickerItem = { id: string; productId: string; productName: string; quantity: number; picked: number; barcode: string };
export type PickerStore = { id: string; name: string; address: string };
export type Shift = { id: string; storeId: string; startsAt: string; endsAt: string; status: string };
export type PickerWorkspace = { completedOrders: number; activeOrders: number; shifts: Shift[] };
