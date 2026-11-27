import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import type { DashboardModels } from '@App/features/dashboard/models';
import { BmwFocusFirstInvalidDirective } from '@Shared/directives/focus-first-invalid.directive';
import { BmwButtonComponent } from '@Ui/index';

@Component({
  selector: 'bmw-scenario-controls',
  imports: [ReactiveFormsModule, BmwButtonComponent, BmwFocusFirstInvalidDirective],
  templateUrl: './scenario-controls.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwControlBar',
  },
})
export class BmwScenarioControlsView {
  public readonly scenarios = input.required<readonly DashboardModels.PredefinedScenario[]>();
  public readonly selectedScenarioLabel = input.required<string>();
  public readonly symptomInput = input.required<string>();
  public readonly loading = input<boolean>(false);

  public readonly scenarioSelect = output<string>();
  public readonly analyzeSubmit = output<DashboardModels.AnalyzeFormSubmit>();

  protected readonly submitted = signal(false);
  protected readonly form = new FormGroup({
    scenarioLabel: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    symptomInput: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(3), Validators.maxLength(1000)],
    }),
  });

  public constructor() {
    effect(() => {
      this.form.patchValue(
        {
          scenarioLabel: this.selectedScenarioLabel(),
          symptomInput: this.symptomInput(),
        },
        { emitEvent: false },
      );
    });
  }

  protected get symptomError(): string | null {
    const control = this.form.controls.symptomInput;

    if (!control.invalid || (!control.touched && !this.submitted())) {
      return null;
    }

    if (control.hasError('required')) {
      return 'Introdu simptomul raportat înainte de a rula diagnoza.';
    }

    if (control.hasError('minlength')) {
      return 'Descrierea simptomului trebuie să aibă cel puțin 3 caractere.';
    }

    return 'Descrierea simptomului depășește limita de 1000 de caractere.';
  }

  protected onScenarioSelected(): void {
    this.submitted.set(false);
    this.scenarioSelect.emit(this.form.controls.scenarioLabel.value);
  }

  protected onSubmit(): void {
    this.submitted.set(true);

    if (this.form.invalid) {
      this.form.markAllAsTouched();

      return;
    }

    this.analyzeSubmit.emit({
      scenarioLabel: this.form.controls.scenarioLabel.value,
      symptomInput: this.form.controls.symptomInput.value.trim(),
    });
  }
}
