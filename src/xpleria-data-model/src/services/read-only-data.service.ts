import { ReadOnlyDataStore } from '../stores/read-only-data.store';
import { BaseDataService } from './base-data.service';

export abstract class ReadOnlyDataService<TKey, TDataType> extends BaseDataService<TKey, TDataType> {
  constructor(hubUrl: string, dataStore: ReadOnlyDataStore<TKey, TDataType>, autoSubscribeDefault = false,
    setupHubConnection = true, autoReconnect = true) {
    super(hubUrl, dataStore, autoSubscribeDefault, setupHubConnection, autoReconnect);
  }

  public remove(id: TKey): boolean {
    return this.dataStore.delete(id);
  }
}
