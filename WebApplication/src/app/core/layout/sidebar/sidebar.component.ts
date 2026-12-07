import { AuthService } from '../../services/auth.service';
import { TranslatePipe } from '@ngx-translate/core';
import { ChangeDetectionStrategy, Component, computed, inject, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';

@Component({
  selector: 'app-sidebar',
  imports: [TranslatePipe, RouterLink, RouterLinkActive, LucideDynamicIcon],
  templateUrl: './sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarComponent {
  readonly auth = inject(AuthService);
  readonly navigate = output<void>();
  protected readonly links = computed(() => this.auth.isAdmin() ? [
    { label: 'admin.overview', path: '/admin', icon: 'layout-dashboard' },
    { label: 'admin.dealerships', path: '/admin/dealerships', icon: 'car-front' },
    { label: 'admin.users', path: '/admin/users', icon: 'users' },
    { label: 'admin.audit', path: '/admin/audit', icon: 'clipboard-list' },
  ] : [
    { label: 'ui.dashboard', path: '/dashboard', icon: 'layout-dashboard' },
    { label: 'ui.candidates', path: '/candidates', icon: 'clipboard-list' },
    { label: 'nav.vehicles', path: '/vehicles', icon: 'car-front' },
    // { label: 'nav.sales', path: '/sales', icon: 'handshake' },
    // { label: 'nav.customers', path: '/customers', icon: 'users' },
    { label: 'nav.finances', path: '/finances', icon: 'wallet' },
    // { label: 'nav.reports', path: '/reports', icon: 'chart-no-axes-combined' },
  ]);
}
