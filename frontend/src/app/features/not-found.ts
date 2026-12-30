import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `
    <div class="container empty">
      <div class="code">404</div>
      <h1>Page not found</h1>
      <p>The page you are looking for does not exist.</p>
      <a routerLink="/" class="btn">Back to Home</a>
    </div>`,
  styles: [`.code { font-size: 84px; font-weight: 800; color: var(--teal); } h1 { color: var(--ink); } .btn { margin-top: 14px; }`]
})
export class NotFound {}
