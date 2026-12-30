import { Component, inject } from '@angular/core';
import { ToastService } from '../core/toast.service';

@Component({
  selector: 'app-toasts',
  template: `
    <div class="wrap">
      @for (toast of toastService.toasts(); track toast.id) {
        <div class="toast" [class.error]="toast.kind === 'error'">{{ toast.message }}</div>
      }
    </div>`,
  styles: [`
    .wrap { position: fixed; bottom: 22px; right: 22px; z-index: 100; display: flex; flex-direction: column; gap: 10px; }
    .toast { background: var(--ink); color: #fff; padding: 13px 19px; border-radius: 11px;
      box-shadow: 0 10px 30px rgba(0,0,0,.22); font-size: 14.5px; max-width: 360px; animation: slide .25s ease; }
    .toast.error { background: var(--danger); }
    @keyframes slide { from { transform: translateY(12px); opacity: 0; } }
  `]
})
export class Toasts { readonly toastService = inject(ToastService); }
