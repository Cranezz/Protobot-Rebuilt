b=$(git hash-object -w --no-filters "$1"); t=$(printf '100644 blob %s\tmac-update-test.yml\n' $b | git mktree); t=$(printf '040000 tree %s\tworkflows\n' $t | git mktree); t=$(printf '040000 tree %s\t.github\n' $t | git mktree)
c=$(git commit-tree $t -m "Mac update test (temporary)"); git ls-tree -r --name-only $c | cat -A; git push -f origin $c:refs/heads/mac-update-test 2>&1 | tail -1
