// Production build (Docker): the app and the API share one origin; nginx forwards /api to the API container.
export const environment = {
  apiUrl: '',
};
