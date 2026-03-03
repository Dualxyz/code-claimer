namespace HttpClientWrapper;

// Demo models matching https://jsonplaceholder.typicode.com
record Post(int UserId, int Id, string Title, string Body);

record NewPost(int UserId, string Title, string Body);