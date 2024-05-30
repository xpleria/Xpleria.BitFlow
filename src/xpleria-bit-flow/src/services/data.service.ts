import { DataStore } from '../stores/data.store';
import { ReadOnlyDataService } from './read-only-data.service';

export abstract class DataService<TKey, TDataType> extends ReadOnlyDataService<TKey, TDataType> {
  constructor(hubUrl: string, public readonly dataStore: DataStore<TKey, TDataType>, autoSubscribeDefault = false, setupHubConnection = true,
    autoReconnect = true) {
    super(hubUrl, dataStore, autoSubscribeDefault, setupHubConnection, autoReconnect);
    for (const hubMethod of [ 'Deleted', 'Updated' ]) {
      this.registerHubMethod(hubMethod);
    }
  }

  public add(obj: TDataType): Promise<TKey> {
    let promise: Promise<TKey> | undefined = undefined;

    if (this.hub?.isConnected) {
      promise = this.addToDatabase(obj);
    } else {
      console.error(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      promise = new Promise<TKey>((res, rej) => {
        rej(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      });
    }

    return promise;
  }

  public delete(id: string): Promise<boolean> {
    let promise: Promise<boolean> | undefined = undefined;

    if (this.hub?.isConnected) {
      promise = this.deleteFromDatabase(id);
    } else {
      console.error(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      promise = new Promise<boolean>((res, rej) => {
        rej(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      });
    }

    return promise;
  }

  public update(obj: TDataType): Promise<boolean> {
    let promise: Promise<boolean> | undefined = undefined;

    if (this.hub?.isConnected) {
      promise = this.updateInDatabase(obj);
    } else {
      console.error(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      promise = new Promise<boolean>((res, rej) => {
        rej(`${this.SERVICE_NAME } Service: Can not send hub message when disconnected.`);
      });
    }

    return promise;
  }

  protected added(obj: TDataType): void {
    this.dataStore.add(this.getId(obj), obj);
  }

  protected deleted(obj: TDataType): void {
    this.dataStore.delete(this.getId(obj));
  }

  protected initialList(objects: Array<TDataType>): void {
    this.isInitializedInternal = true;
    this.dataStore.initialList(new Map(objects.map((o) => [ this.getId(o), o ])));
    this.initializedResolve();
  }

  protected addToDatabase(obj: TDataType): Promise<TKey> {
    if (!this.hub) {
      return new Promise<TKey>((res, rej) => {
        rej(`${this.name} Service is not initialized`);
      });
    }

    return this.hub.sendMessage('Add', obj);
  }

  protected deleteFromDatabase(id: string): Promise<boolean> {
    if (!this.hub) {
      return new Promise<boolean>((res, rej) => {
        rej(`${this.name} Service is not initialized`);
      });
    }

    return this.hub.sendMessage('Delete', id);
  }

  protected updateInDatabase(obj: TDataType): Promise<boolean> {
    if (!this.hub) {
      return new Promise<boolean>((res, rej) => {
        rej(`${this.name} Service is not initialized`);
      });
    }

    return this.hub.sendMessage('Update', obj);
  }

  protected updated(obj: TDataType): void {
    this.dataStore.update(this.getId(obj), obj);
  }
}
