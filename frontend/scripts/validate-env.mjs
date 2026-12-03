import{existsSync}from'node:fs';const p='apps/customer-app/.env';if(!existsSync(p))console.warn(p+' is missing; copy .env.example and set local values.');
