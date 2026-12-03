export type Session = { accessToken: string; userId?: string; name: string; email?: string; role: string };
export type Row = Record<string, unknown> & { id?: string };
export type Summary = { activeProducts: number; availableUnits: number; totalOrders: number; deliveredOrders: number };
