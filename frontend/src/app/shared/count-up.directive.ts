import { Directive, ElementRef, effect, inject, input } from '@angular/core';

/** Animates a number counting up to its value: <span [appCountUp]="rooms().length"></span>. */
@Directive({ selector: '[appCountUp]' })
export class CountUp {
  readonly value = input.required<number>({ alias: 'appCountUp' });

  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private current = 0;
  private frame = 0;

  constructor() {
    effect((onCleanup) => {
      const target = this.value();
      const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
      if (reduceMotion) {
        this.show(target);
        return;
      }

      const from = this.current;
      const startedAt = performance.now();
      const duration = 900;
      const step = (now: number) => {
        const progress = Math.min((now - startedAt) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3); // ease-out
        this.show(Math.round(from + (target - from) * eased));
        if (progress < 1) this.frame = requestAnimationFrame(step);
      };
      this.frame = requestAnimationFrame(step);
      onCleanup(() => cancelAnimationFrame(this.frame));
    });
  }

  private show(value: number): void {
    this.current = value;
    this.element.textContent = String(value);
  }
}
