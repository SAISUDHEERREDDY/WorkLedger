import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, map, of, switchMap } from 'rxjs';
import { Client, Invoice, Project, WorkTask } from './models';

@Injectable({ providedIn: 'root' })
export class WorkspaceApiService {
  constructor(private readonly http: HttpClient) {}

  loadWorkspace() {
    return forkJoin({
      clients: this.http.get<Client[]>('/api/clients'),
      projects: this.http.get<Project[]>('/api/projects'),
      invoices: this.http.get<Invoice[]>('/api/invoices'),
    }).pipe(switchMap(data => {
      const taskRequests = data.projects.map(project =>
        this.http.get<WorkTask[]>(`/api/projects/${project.id}/tasks`));
      return (taskRequests.length ? forkJoin(taskRequests) : of([] as WorkTask[][])).pipe(
        map(taskGroups => ({ ...data, tasks: taskGroups.flat() })));
    }));
  }
}
