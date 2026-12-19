import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from './auth.service';
import { WorkspaceApiService } from './workspace-api.service';
import { Client, Invoice, Project, WorkTask } from './models';

type Section = 'overview' | 'projects' | 'tasks' | 'invoices' | 'clients';

@Component({
  imports: [CommonModule, FormsModule],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(WorkspaceApiService);
  protected readonly section = signal<Section>('overview');
  protected readonly loading = signal(false);
  protected readonly busy = signal(false);
  protected readonly authError = signal('');
  protected readonly workspaceError = signal('');
  protected readonly clients = signal<Client[]>([]);
  protected readonly projects = signal<Project[]>([]);
  protected readonly tasks = signal<WorkTask[]>([]);
  protected readonly invoices = signal<Invoice[]>([]);
  protected readonly query = signal('');
  protected readonly today = new Date();
  protected readonly registerMode = signal(false);
  protected email = '';
  protected password = '';
  protected displayName = '';

  protected readonly title = computed(() => ({
    overview: 'Overview', projects: 'Projects', tasks: 'Tasks', invoices: 'Invoices', clients: 'Clients',
  })[this.section()]);
  protected readonly activeProjects = computed(() => this.projects().filter(x => x.status === 'Active').length);
  protected readonly openTasks = computed(() => this.tasks().filter(x => x.status !== 'Done').length);
  protected readonly doneTasks = computed(() => this.tasks().filter(x => x.status === 'Done').length);
  protected readonly pendingTasks = computed(() => this.tasks().filter(x => x.status !== 'Done'));
  protected readonly outstanding = computed(() => this.invoices()
    .filter(x => ['Sent', 'Overdue'].includes(x.status)).reduce((sum, x) => sum + x.total, 0));
  protected readonly recentInvoices = computed(() => [...this.invoices()]
    .sort((a, b) => b.issueDate.localeCompare(a.issueDate)).slice(0, 5));
  protected readonly filteredProjects = computed(() => this.projects().filter(x =>
    `${x.name} ${x.status}`.toLowerCase().includes(this.query().toLowerCase())));
  protected readonly filteredTasks = computed(() => this.tasks().filter(x =>
    `${x.title} ${x.status}`.toLowerCase().includes(this.query().toLowerCase())));
  protected readonly filteredInvoices = computed(() => this.invoices().filter(x =>
    `${x.invoiceNumber} ${x.status}`.toLowerCase().includes(this.query().toLowerCase())));
  protected readonly filteredClients = computed(() => this.clients().filter(x =>
    `${x.name} ${x.email} ${x.companyName ?? ''}`.toLowerCase().includes(this.query().toLowerCase())));

  constructor() {
    if (this.auth.session()) this.loadWorkspace();
  }

  protected submitAuth() {
    this.authError.set('');
    this.busy.set(true);
    const action = this.registerMode()
      ? this.auth.register(this.displayName, this.email, this.password)
      : this.auth.login(this.email, this.password);
    action.subscribe({
      next: () => { this.busy.set(false); this.loadWorkspace(); },
      error: err => {
        this.busy.set(false);
        this.authError.set(err.status === 401 ? 'Email or password did not match.'
          : err.error?.message ?? 'We could not sign you in. Check the API is running and try again.');
      },
    });
  }

  protected logout() {
    this.auth.logout();
    this.clients.set([]); this.projects.set([]); this.tasks.set([]); this.invoices.set([]);
  }

  protected navigate(section: Section) {
    this.section.set(section);
    this.query.set('');
  }

  protected loadWorkspace() {
    this.loading.set(true);
    this.workspaceError.set('');
    this.api.loadWorkspace().subscribe({
      next: result => {
        this.clients.set(result.clients); this.projects.set(result.projects);
        this.tasks.set(result.tasks); this.invoices.set(result.invoices); this.loading.set(false);
      },
      error: () => { this.loading.set(false); this.workspaceError.set('Your workspace could not be loaded. Check your API connection and refresh.'); },
    });
  }

  protected clientName(id: string) { return this.clients().find(x => x.id === id)?.name ?? 'Client'; }
  protected projectName(id: string) { return this.projects().find(x => x.id === id)?.name ?? 'Project'; }
  protected statusClass(status: string) { return status.toLowerCase().replaceAll(' ', '-'); }
  protected formatCurrency(value: number) {
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(value);
  }
}
