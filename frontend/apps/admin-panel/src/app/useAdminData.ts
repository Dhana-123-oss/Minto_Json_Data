import { useCallback } from 'react';
import type { Dispatch, SetStateAction } from 'react';
import { api } from '../services/api';
import type { Row, Summary } from '../types';
import type { Category, Report } from '../types/admin';
import { endpointFor, unwrap } from './adminConfig';

type AdminDataOptions = {
  active: string;
  token?: string;
  setRows: Dispatch<SetStateAction<Row[]>>;
  setCategories: Dispatch<SetStateAction<Category[]>>;
  setSummary: Dispatch<SetStateAction<Summary | null>>;
  setReport: Dispatch<SetStateAction<Report | null>>;
  setLoading: Dispatch<SetStateAction<boolean>>;
  setError: Dispatch<SetStateAction<string>>;
};

export function useAdminData({
  active,
  token,
  setRows,
  setCategories,
  setSummary,
  setReport,
  setLoading,
  setError,
}: AdminDataOptions) {
  const loadDashboard = useCallback(async () => {
    if (!token) return;

    setLoading(true);
    setError('');
    const [summaryResult, reportResult] = await Promise.allSettled([
      api<Summary>('/operations/admin/summary', {}, token),
      api<Report>('/features/reports', {}, token),
    ]);

    if (summaryResult.status === 'fulfilled') {
      setSummary(summaryResult.value);
    } else {
      setError(summaryResult.reason?.message || 'Dashboard summary is unavailable.');
    }

    if (reportResult.status === 'fulfilled') {
      setReport(reportResult.value);
    }
    setLoading(false);
  }, [token, setError, setLoading, setReport, setSummary]);

  const loadSection = useCallback(async () => {
    if (!token) return;
    if (active === 'dashboard') {
      await loadDashboard();
      return;
    }

    const endpoint = endpointFor[active];
    if (!endpoint) {
      setRows([]);
      setError('');
      return;
    }

    setLoading(true);
    setError('');
    setRows([]);

    try {
      if (active === 'configuration') {
        setRows([await api<Row>('/admin/central/checkout-rules', {}, token)]);
      } else if (active === 'system') {
        setRows([await api<Row>('/identity/admin-auth-config', {}, token)]);
      } else if (active === 'access') {
        const [permissions, audit, logins, grants, catalog] = await Promise.allSettled([
          api<{ userId?: string; role?: string; permissions?: string[] }>('/features/permissions', {}, token),
          api<unknown>('/features/audit', {}, token),
          api<unknown>('/features/login-history', {}, token),
          api<unknown>('/admin/central/role-permissions', {}, token),
          api<string[]>('/admin/central/permission-catalog', {}, token),
        ]);
        const permissionRows: Row[] = permissions.status === 'fulfilled'
          ? (permissions.value.permissions || []).map(permission => ({
              source: 'Current permissions',
              userId: permissions.value.userId,
              role: permissions.value.role,
              permission,
            }))
          : [];
        const auditRows = audit.status === 'fulfilled'
          ? unwrap(audit.value).map(row => ({ source: 'Audit log', ...row }))
          : [];
        const loginRows = logins.status === 'fulfilled'
          ? unwrap(logins.value).map(row => ({ source: 'Login history', ...row }))
          : [];
        const currentGrants = grants.status === 'fulfilled' ? unwrap(grants.value) : [];
        const grantRows: Row[] = catalog.status === 'fulfilled'
          ? ['Manager', 'Picker'].flatMap(role => catalog.value.map(permission => ({
              source: 'Role grant',
              role,
              permission,
              enabled: currentGrants.find(row => row.role === role && row.permission === permission)?.enabled === true,
            })))
          : currentGrants.map(row => ({ source: 'Role grant', ...row }));

        setRows([...permissionRows, ...grantRows, ...auditRows, ...loginRows]);
        if (permissions.status === 'rejected' && audit.status === 'rejected' && logins.status === 'rejected' && grants.status === 'rejected') {
          setError('Audit and access records could not be loaded.');
        }
      } else if (active === 'catalog') {
        const [data, categoryData] = await Promise.all([
          api<unknown>(endpoint.path, {}, token),
          api<Category[]>('/features/catalog/categories', {}, token),
        ]);
        const products = unwrap(data);
        const enriched = await Promise.all(products.map(async product => ({
          ...product,
          imageCount: (await api<unknown[]>(`/admin/central/products/${product.id}/images`, {}, token)).length,
        })));
        setRows(enriched);
        setCategories(categoryData);
      } else if (active === 'geography') {
        const [cities, zones] = await Promise.all([
          api<Row[]>('/admin/central/cities', {}, token),
          api<Row[]>('/admin/central/zones', {}, token),
        ]);
        setRows([
          ...cities.map(row => ({
            id: row.id,
            entityType: 'City',
            name: row.name,
            code: row.code,
            cityId: row.id,
            cityName: row.name,
            timeZoneId: row.timeZoneId,
            storeId: '—',
            isActive: row.isActive,
            updatedAt: row.createdAt,
          })),
          ...zones.map(row => ({
            id: row.id,
            entityType: 'Service zone',
            name: row.name,
            code: '—',
            cityId: row.cityId,
            cityName: cities.find(city => city.id === row.cityId)?.name || row.cityId,
            timeZoneId: '—',
            storeId: row.storeId,
            isActive: row.isActive,
            updatedAt: row.updatedAt,
            boundaryGeoJson: row.boundaryGeoJson,
          })),
        ]);
      } else if (active === 'serviceability') {
        setRows(unwrap(await api<unknown>(endpoint.path, {}, token)));
      } else if (active === 'payouts') {
        const [payouts, accounts] = await Promise.all([
          api<unknown>('/admin/central/payouts', {}, token),
          api<unknown>('/admin/central/payout-accounts', {}, token),
        ]);
        setRows([
          ...unwrap(payouts).map(row => ({ ...row, entityType: 'Payout' })),
          ...unwrap(accounts).map(row => ({ ...row, id: `account:${row.id}`, entityType: 'Connected account' })),
        ]);
      } else if (active === 'pricing') {
        setRows(unwrap(await api<unknown>(endpoint.path, {}, token)));
      } else if (active === 'pickers' || active === 'managers') {
        const data = unwrap(await api<unknown>(endpoint.path, {}, token));
        setRows(data.filter(row => active === 'pickers'
          ? String(row.role).toLowerCase().includes('picker')
          : String(row.role).toLowerCase().includes('manager') || String(row.role).toLowerCase().includes('supervisor')));
      } else if (active === 'analytics') {
        setRows([await api<Row>(endpoint.path, {}, token)]);
      } else if (active === 'reconciliation') {
        const report = await api<{ totals: Record<string, number>; records: Row[] }>(endpoint.path, {}, token);
        setRows([{ entityType: 'Period totals', ...report.totals }, ...report.records]);
      } else if (active === 'darkstores' || active === 'skus' || active === 'payments') {
        setRows(unwrap(await api<unknown>(endpoint.path, {}, token)));
      } else {
        setRows(unwrap(await api<unknown>(endpoint.path, {}, token)));
      }
    } catch (err) {
      setError((err as Error).message || 'Could not load this section.');
    } finally {
      setLoading(false);
    }
  }, [active, loadDashboard, token, setCategories, setError, setLoading, setRows]);

  return loadSection;
}
