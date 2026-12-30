/**
 * Production (MonsterASP): relative '/api' works when the Angular site and the API
 * are published on the SAME domain (Angular files in wwwroot, API under /api or same app).
 * If the API is on a subdomain instead, change this to e.g. 'https://api.yourdomain.com/api'
 * and rebuild. See frontend/README.md.
 */
export const environment = { production: true, apiUrl: '/api' };
