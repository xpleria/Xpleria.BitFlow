import { HubService } from './hub.service';
import { ReadOnlyDataStore } from '../stores/read-only-data.store';

export abstract class BaseDataService<TKey, TDataType> extends HubService {
  protected initializedResolve!: (value?: void | PromiseLike<void>) => void;
  protected isInitializedInternal = false;

  public readonly dataStore: ReadOnlyDataStore<TKey, TDataType>;
  public initialized: Promise<void>;

  public get isInitialized(): boolean {
    return this.isInitializedInternal;
  }

  constructor(hubUrl: string, dataStore: ReadOnlyDataStore<TKey, TDataType>, autoSubscribeDefault = false,
    setupHubConnection = true, autoReconnect = true) {
    super(dataStore.name, hubUrl, [ 'Added', 'InitialList' ], autoSubscribeDefault, setupHubConnection, autoReconnect);
    this.dataStore = dataStore;
    this.initialized = new Promise<void>((res) => {
      this.initializedResolve = res;
    });
  }

  public getAll(): Array<TDataType> {
    return Array.from(this.dataStore.items.values());
  }

  public getMultiple(lastUpdated: string, count = 0): Promise<Array<TDataType>> {
    // TODO: Get from local data store
    let promise: Promise<Array<TDataType>> | undefined = undefined;

    if (this.hub?.isConnected) {
      if (!lastUpdated) {
        if (count <= 0) {
          console.warn(`${this.SERVICE_NAME } Service: Invalid arguments for GetMultiple '${ lastUpdated }', '${ count }', using GetAll.`);
          promise = this.hub.sendMessage('GetAll');
        } else {
          promise = this.hub.sendMessage('GetMultiple', count);
        }
      } else if (count < 0) {
        console.warn(`${this.SERVICE_NAME } Service: Invalid argument count for GetMultiple '${ count }', using count = 0.`);
        promise = this.hub.sendMessage('GetMultiple', lastUpdated, 0);
      } else {
        promise = this.hub.sendMessage('GetMultiple', lastUpdated, count);
      }
    } else {
      console.error(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      promise = new Promise<Array<TDataType>>((res, rej) => {
        rej(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      });
    }

    return promise;
  }

  public getOne(id: TKey): TDataType | undefined {
    return this.dataStore.get(id);
  }

  protected added(obj: TDataType): void {
    this.dataStore.add(this.getId(obj), obj);
  }

  protected initialList(objects: Array<TDataType>): void {
    this.isInitializedInternal = true;
    this.dataStore.initialList(new Map(objects.map((o) => [ this.getId(o), o ])));
    this.initializedResolve();
  }

  protected abstract getId(obj: TDataType): TKey;
}
