import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { API_BASE_URL } from '../../configuration/api.config';

export interface AdminPage<T> {
  items: T[];
  totalCount: number;
}
export interface AdminOverview {
  dealerships: number;
  activeDealerships: number;
  suspendedDealerships: number;
  users: number;
  admins: number;
}
export interface AdminDealership {
  id: number;
  name: string;
  isActive: boolean;
  createdAt: string;
  userCount: number;
}
export interface AdminUser {
  id: number;
  email: string;
  isActive: boolean;
  dealershipId: number | null;
  dealershipName: string | null;
  dealershipIsActive: boolean | null;
  roles: string[];
  canManage: boolean;
}
export interface AdminDetails {
  dealership: AdminDealership;
  users: AdminPage<AdminUser>;
}
export interface AdminAudit {
  id: number;
  actorEmail: string;
  action: number;
  targetId: number;
  targetLabel: string;
  reason: string;
  createdAt: string;
}
export interface AdminQuery {
  search: string;
  offset: number;
  limit: number;
  isActive: boolean | null;
}
export interface AccessChange {
  isActive: boolean;
  expectedIsActive: boolean;
  reason: string;
}

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/admin`;
  overview() {
    return this.http.get<AdminOverview>(`${this.url}/overview`);
  }
  dealerships(query: AdminQuery) {
    return this.http.get<AdminPage<AdminDealership>>(`${this.url}/dealerships`, {
      params: this.params(query),
    });
  }
  users(query: AdminQuery) {
    return this.http.get<AdminPage<AdminUser>>(`${this.url}/users`, { params: this.params(query) });
  }
  details(id: number, query: AdminQuery) {
    return this.http.get<AdminDetails>(`${this.url}/dealerships/${id}`, {
      params: this.params(query),
    });
  }
  audit(query: AdminQuery) {
    return this.http.get<AdminPage<AdminAudit>>(`${this.url}/audit`, {
      params: this.params(query),
    });
  }
  access(kind: 'dealerships' | 'users', id: number, change: AccessChange) {
    return this.http.patch<void>(`${this.url}/${kind}/${id}/access`, change);
  }
  private params(query: AdminQuery) {
    let params = new HttpParams()
      .set('search', query.search)
      .set('offset', query.offset)
      .set('limit', query.limit);
    if (query.isActive !== null) params = params.set('isActive', query.isActive);
    return params;
  }
}
