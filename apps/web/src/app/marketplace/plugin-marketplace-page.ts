import { DatePipe, DOCUMENT, Location } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type {
  GitHubAuthorizationStart,
  PluginConnectionRequest,
  PluginHealth,
  PluginListing,
  PluginResources,
} from '../api-contracts';
import { ApiClient } from '../http/api-client';
import { message } from '../http/api-error';
import { Session } from '../authentication/session';
import { GitHubImport } from './github-import';
import { monogram } from './listing-labels';

@Component({
  imports: [DatePipe, FormsModule, RouterLink, GitHubImport],
  templateUrl: './plugin-marketplace-page.html',
  styleUrls: ['./marketplace-page.scss', './plugin-marketplace-page.scss'],
})
export class PluginMarketplacePage {
  private readonly api = inject(ApiClient);
  private readonly document = inject(DOCUMENT);
  protected readonly listings = httpResource<PluginListing[]>(() => '/api/plugins');
  protected readonly session = inject(Session);
  protected readonly importing = signal(false);
  protected readonly health = signal<Record<string, PluginHealth>>({});
  protected readonly healthLabels: Record<string, string> = {
    verified: 'Connection verified.',
    credentialRejected: 'Credential rejected. Reconnect with a valid token.',
    accessDenied: 'Access denied. Check the credential permissions or agent configuration.',
    rateLimited: 'Provider rate limit reached. Try again later.',
    unavailable: 'Provider unavailable. Try again later.',
  };
  protected readonly editing = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly status = signal('');
  protected readonly resources = signal<{ id: string; names: string[] } | null>(null);
  protected readonly message = message;
  protected readonly monogram = monogram;
  protected token = '';
  protected endpoint = '';
  protected agent = '';

  constructor() {
    const query = inject(ActivatedRoute).snapshot.queryParamMap;
    const code = query.get('code');
    const state = query.get('state');
    const denied = query.has('error');
    if (code || state || denied) {
      inject(Location).replaceState('/marketplace/plugins');
      if (code && state && !denied) {
        void this.run(async () => {
          await this.api.post('/plugins/github/authorization/complete', { code, state });
          this.listings.reload();
          this.status.set('GitHub App connected.');
        });
      } else {
        this.error.set('GitHub App authorization was cancelled or could not be verified.');
      }
    }
  }

  protected async authorizeGitHub(): Promise<void> {
    await this.run(async () => {
      const result = await this.api.post<GitHubAuthorizationStart>(
        '/plugins/github/authorization/start',
      );
      this.document.location.assign(result.url);
    });
  }

  protected edit(plugin: PluginListing): void {
    this.importing.set(false);
    this.token = '';
    this.endpoint = plugin.projectEndpoint ?? '';
    this.agent = plugin.agentName ?? '';
    this.error.set('');
    this.status.set('');
    this.resources.set(null);
    this.editing.set(plugin.id);
  }

  protected cancel(): void {
    this.token = '';
    this.editing.set(null);
    this.error.set('');
  }

  protected async connect(plugin: PluginListing): Promise<void> {
    const request: PluginConnectionRequest = { token: this.token.trim() };
    if (plugin.id === 'azure-foundry') {
      request.projectEndpoint = this.endpoint.trim();
      request.agentName = this.agent.trim();
    }
    this.token = '';
    await this.run(async () => {
      await this.api.put(this.connectionPath(plugin.id), request);
      this.clearHealth(plugin.id);
      this.editing.set(null);
      this.listings.reload();
      this.status.set(plugin.name + ' connected.');
    });
  }

  protected async disconnect(plugin: PluginListing): Promise<void> {
    this.cancel();
    this.importing.set(false);
    await this.run(async () => {
      await this.api.delete(this.connectionPath(plugin.id), undefined);
      this.listings.reload();
      this.clearHealth(plugin.id);
      this.status.set(plugin.name + ' disconnected.');
    });
  }

  protected async browse(plugin: PluginListing): Promise<void> {
    this.cancel();
    await this.run(async () => {
      const result = await this.api.get<PluginResources>('/plugins/' + plugin.id + '/resources');
      this.resources.set({ id: plugin.id, names: result.names });
    });
  }

  protected async checkHealth(plugin: PluginListing): Promise<void> {
    await this.run(async () => {
      const result = await this.api.post<PluginHealth>('/plugins/' + plugin.id + '/health');
      this.health.update((checks) => ({ ...checks, [plugin.id]: result }));
    });
  }

  private clearHealth(id: string): void {
    this.health.update((checks) => {
      const next = { ...checks };
      delete next[id];
      return next;
    });
  }

  private connectionPath(id: string): string {
    return '/plugins/' + id + '/connection';
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.status.set('');
    this.resources.set(null);
    try {
      await action();
    } catch (error) {
      this.error.set(message(error));
    } finally {
      this.busy.set(false);
    }
  }
}
