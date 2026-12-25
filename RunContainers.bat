@echo off
echo Starting MySQL container...

docker run -d ^
  --name mysql-intranet ^
  -p 3306:3306 ^
  -v mysql-data:/var/lib/mysql ^
  -e MYSQL_ROOT_PASSWORD=change_me_root ^
  -e MYSQL_DATABASE=tirolerbandaalburg_dev ^
  -e MYSQL_USER=ta-intra ^
  -e MYSQL_PASSWORD=devpassword ^
  mysql:8.0

echo MySQL container started.

docker run -d --rm -p 1025:1025 -p 8025:8025 axllent/mailpit