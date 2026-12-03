import{api}from'../../../services/api';import type{Product}from'../../../types';
export const listProducts=()=>api<Product[]>('/features/catalog/products');
export const setAvailableStock=(productId:string,available:number)=>api(`/features/catalog/products/${productId}/stock`,{available},'PUT');
export const createCatalogProduct=(product:{name:string;category:string;price:number;stock:number;isActive:boolean})=>api('/features/catalog/products',product);
