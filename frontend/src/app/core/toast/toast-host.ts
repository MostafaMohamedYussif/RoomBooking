import { Component, inject } from '@angular/core';
import { ToastService } from './toast.service';

@Component({
  selector: 'app-toast-host',
  template: `
    <div class="toasts" aria-live="polite">
      @for (toast of toastService.toasts(); track toast.id) {
        <div class="toast" [class.toast-error]="toast.kind === 'error'" role="status">
          <span class="toast-icon" aria-hidden="true">{{ toast.kind === 'error' ? '!' : '✓' }}</span>
          <span class="toast-message">{{ toast.message }}</span>
          <button type="button" class="toast-close" aria-label="Dismiss" (click)="toastService.dismiss(toast.id)">×</button>
        </div>
      }
    </div>
  `,
  styles: `
    .toasts {
      position: fixed;
      right: 1.25rem;
      bottom: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 0.6rem;
      z-index: 100;
      max-width: min(26rem, calc(100vw - 2.5rem));
    }
    .toast {
      display: flex;
      align-items: flex-start;
      gap: 0.75rem;
      padding: 0.85rem 1rem;
      background: var(--ink);
      color: #fff;
      border-radius: 12px;
      box-shadow: var(--shadow-lg);
      animation: toast-in 0.25s ease-out;
    }
    .toast-icon {
      flex: none;
      display: grid;
      place-items: center;
      width: 1.4rem;
      height: 1.4rem;
      border-radius: 50%;
      background: var(--green);
      font-size: 0.8rem;
      font-weight: 700;
    }
    .toast-error .toast-icon {
      background: var(--red);
    }
    .toast-message {
      flex: 1;
      font-size: 0.92rem;
      line-height: 1.4;
    }
    .toast-close {
      flex: none;
      background: none;
      border: none;
      color: rgba(255, 255, 255, 0.6);
      font-size: 1.2rem;
      line-height: 1;
      padding: 0;
      cursor: pointer;
    }
    .toast-close:hover {
      color: #fff;
    }
    @keyframes toast-in {
      from {
        opacity: 0;
        transform: translateY(0.75rem);
      }
    }
  `,
})
export class ToastHost {
  protected readonly toastService = inject(ToastService);
}
