using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class Player : MonoBehaviour
{
    //player's sprite renderer for later player sprite flipping
    public SpriteRenderer mySprite;
    //player Rigidbody component
    public Rigidbody2D myBody;

    //Game UI (texts) references
    public TMP_Text titleText;
    public TMP_Text instructionText;
    public TMP_Text playerLives;
    public TMP_Text winText;

    //Unity's Player input system
    private InputAction moveInput;
    
    //basic player movement variables
    private Vector2 inputForce;
    public float speed;
    public float jumpForce;
    public float bounceForce;
    
    //player jump action variables
    private bool jumpHolding;
    private bool jumpPressed;

    //player's ground checker
    public Transform groundChecker;
    public float checkSize = 0.1f;
    public LayerMask groundLayer;
    private bool onGround;

    //enemy checker
    public LayerMask enemyLayer;

    //player lives and damage intervals
    private int lives;
    private float damageInterval = 3f;
    private float allowDamageTime;
    //next Goomba flashes' timer during damage intervals (wait this long in between invisible and visible-flash)
    private float flashTime;
    
    //invincible star
    private float starTimer;
    public GameObject starEffect;
    private AudioSource starSound;
    
    //fireball
    public Rigidbody2D fireBall;
    public float fireBallSpeed;
    private bool hasFireBall = false;
    public GameObject flowerEffect;
    //fireball sounds
    public AudioSource fireBallSound;
    public AudioClip flowerPickUp;
    public AudioClip fireShot;

    //game states
    private bool started;
    private bool won;
    private bool restart;
    
    //sound effects
    public AudioSource bgmSound;
    public AudioSource winSound;
    public AudioSource gameOverSound;
    public AudioSource fireSound;
    public AudioSource stompSound;
    public AudioSource bumpSound;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //player movement input
        moveInput = InputSystem.actions["Move"];
        moveInput.Enable();
        
        //set player lives
        lives = 3;
        //the damage timer to 0 at first
        allowDamageTime = 0f;
        
        //all game state to false first
        started = false;
        won = false;
        restart = false;
        onGround = false;
        
        //clear player's movement and jump inputs
        ResetPlayer();
        
        //set star and fireball (flower) sound effect and hide the effect from the game before player picks it up
        starSound = starEffect.GetComponent<AudioSource>();
        starEffect.SetActive(false);
        flowerEffect.SetActive(false);

        //set screen text and player lives' text
        playerLives.text = "HP: " + lives;
        titleText.gameObject.SetActive(true);
        instructionText.gameObject.SetActive(true);
        playerLives.gameObject.SetActive(false);
        winText.gameObject.SetActive(false);

        //pause game's time until game starts (press space)
        Time.timeScale = 0f;
    }

    // Update is called once per frame
    void Update()
    {
        //allow game to restart after GAME OVER sound stops playing
        if (restart == true)
        {
            //when GAME OVER sound is not playing anymore, player then can restart the level
            if (gameOverSound.isPlaying == false)
            {
                RestartLevel();
            }
        }else if (Keyboard.current.rKey.wasPressedThisFrame)
                //if player press R key, restart the game
            {
                RestartLevel();
            }
            //if player win the game, press space to return to title screen
            else if (won == true)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                RestartLevel();
            }
        }
        else
        {
            //if game has not started, press space to start game
            if (started == false && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                StartGame();
            }

            //if game is started
            if (started == true)
            {
                //horizontal movements
                //read the input force (on different directions) on the keyboard
                inputForce = moveInput.ReadValue<Vector2>();

                //player's sprite maintains it's current facing
                if (inputForce.x > 0f)
                {
                    //make sure player can maintain horizontal speed even when jumping
                    inputForce.x = 1f;
                    mySprite.flipX = false;
                }
                //player's sprite flips when moving left
                else if (inputForce.x < 0f)
                {
                    //make sure player can maintain horizontal speed even when jumping
                    inputForce.x = -1f;
                    mySprite.flipX = true;
                }

                //vertical movements
                //if UP is pressed, request a jump
                //0.5 makes sure when player presses both UP arrow and LEFT OR RIGHT arrow, player can still jump
                if (inputForce.y > 0.5f && jumpHolding == false)
                {
                    jumpPressed = true;
                }

                //if UP is still held for the rest of the frames, set jump holding to true
                if (inputForce.y > 0.5f)
                {
                    jumpHolding = true;
                }
                else
                {
                    jumpHolding = false;
                }
                
                //if player press F, shoot the fireball
                if (Keyboard.current.fKey.wasPressedThisFrame)
                {
                    ShootFireBall();
                }
                
                //have flower rotating around Goomba when picked up the flower
                if (hasFireBall == true)
                {
                    flowerEffect.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                }
                
                //if Goomba picks up the star
                if (starTimer > 0f)
                {
                    if (Time.time < starTimer)
                    {
                        //rotate the small star around player when star is activated
                        starEffect.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                    }
                    else
                    {
                        //resume the bgm once star effect is off
                        EndStar();
                        bgmSound.UnPause();
                    }
                }
            }
        }
        //Goomba's damage flash
        DamageFlash();
    }

    //physics movement update
    void FixedUpdate()
    {
        //if game is started
        if (started == true && won == false && restart == false)
        {
            //define judgment conditions for on ground checker
            onGround = Physics2D.OverlapCircle(groundChecker.position, checkSize, groundLayer);

            //move player avatar left and right with Rigidbody component
            myBody.linearVelocityX = inputForce.x * speed;

            //if jump is requested
            if (jumpPressed == true)
            {
                //if player avatar is touching the ground, player can jump
                if (onGround == true && myBody.linearVelocityY <= 0.1f)
                {
                    myBody.linearVelocityY = jumpForce;
                    onGround = false;
                }

                //once jumped jumPressed check will be false
                jumpPressed = false;
            }
        }
    }
    
    //check Goomba's collision with the enemies and hazards and offer responses
    void CheckCollision(Collision2D collision)
    {
        //if in game and enemy is still in game
        if (started == true && won == false && restart == false &&
            collision.gameObject.activeInHierarchy == true)
        {
            //if Goomba touches an enemy
            if (collision.gameObject.CompareTag("Enemy"))
            {
                //assume Goomba hasn't landed on enemy's head first
                bool jumpedOnEnemy = false;
                //check every point of contact of where Goomba is touching the enemy
                for (int i = 0; i < collision.contactCount; i++) 
                //contactCount is Unity's collider check function calculating how many points are involved in this contact
                {
                    //if every point of contact in this collision array Goomba has touched the enemy in 45 degrees to straight upper direction
                    if (collision.GetContact(i).normal.y >= 0.707)
                    {
                        jumpedOnEnemy = true;
                    }
                }

                if (jumpedOnEnemy == true)
                {
                    //play stomp sound effect
                    stompSound.Play();
                    
                    //destroy the enemy immediately after the stomp
                    collision.gameObject.SetActive(false);
                    Destroy(collision.gameObject);

                    //bounce Goomba upward when Goomba destroys an enemy
                    myBody.linearVelocityY = bounceForce;
                    onGround = false;
                }
                else
                {
                    //touch an enemy from the side causes damage
                    TakeDamage(bumpSound);
                }
            }
            //if player touches a hazard, player takes 1 damage
            else if (collision.gameObject.CompareTag("Hazard"))
            {
                TakeDamage(fireSound);
            }
        }
    }
    
    
    //if player jumps onto an enemy, enemy gets destroyed
    void OnCollisionEnter2D(Collision2D collision)
    { 
        CheckCollision(collision);   
    }

    //if player keeps colliding with the enemies or the hazards
    void OnCollisionStay2D(Collision2D collision)
    { 
        CheckCollision(collision);
    }

    //if player enters different special zones
    void OnTriggerEnter2D(Collider2D other)
    {
        //make sure is in game
        if (started == true && won == false && restart == false)
        {
            //if entered environmental hazard zone like fire, take damage
            if (other.CompareTag("Hazard"))
            {
                TakeDamage(fireSound);
            }
            else if (other.CompareTag("FallZone"))
                //if entered fall zone, restart the game
            {
               GameOver();
            }
            else if (other.CompareTag("Star"))
            {
                //protect player for 5 seconds when player picks up a star
                starTimer = Time.time + 5f;
                
                //change Goomba's sprite color after picking up a star
                playerLives.text = "HP: " + lives + " INVINCIBLE";
                
                //active pick up star effect
                starEffect.SetActive(true);
                
                //play pick up star sound, pause the BGM
                if (starSound.isPlaying == false)
                {
                    bgmSound.Pause();
                    starSound.Play();
                }
                
                //destroy star once Goomba picks it up
                Destroy(other.gameObject);
            }
            else if (other.CompareTag("Flower")&& other.gameObject.activeInHierarchy == true)
            {
                //pick up fire flower to get fireball
                hasFireBall = true;
                //show the little flower rotating around Goomba
                flowerEffect.SetActive(true);
                //destroy flower
                other.gameObject.SetActive(false);
                Destroy(other.gameObject);
                fireSound.PlayOneShot(flowerPickUp);
            }
            else if (other.CompareTag("Finish"))
                //if entered finish zone, end the game
            {
                //if player reaches the Win Zone, stop playing BGM and play the winning BGM
                won = true;
                bgmSound.Stop();
                winSound.Play();
                //reset all the inputs and rigidbody
                inputForce = Vector2.zero;
                myBody.linearVelocity = Vector2.zero;
                
                //pause game's time
                Time.timeScale = 0f;
                
                //set UI text
                playerLives.gameObject.SetActive(false);
                winText.gameObject.SetActive(true);
            }
        }
    }

    //if player keeps staying in hazard zone
    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Hazard"))
        {
            TakeDamage(fireSound);
        }
    }

    //damage calculations
    void TakeDamage(AudioSource damageSound)
    {
        //make sure in game and last damage is more than allowDamageTime (3s)
        if (started == true && won == false && restart == false && Time.time >= allowDamageTime && Time.time >= starTimer)
        {
            //player lives minus one every time TakeDamage is triggered
            lives -= 1;
            
            //print new player lives to UI
            playerLives.text = "HP: " + lives;
            //play take damage sound
            damageSound.Play();
            //give player some allowDamageTime for the next damage
            allowDamageTime = Time.time + damageInterval;
            
            //allow flash to happen as soon as Goomba takes any damage
            flashTime = Time.time;
            
            //if player life is fewer than or equal to 0, play GAME OVER sound and restart the game
            if (lives <= 0)
            {
               GameOver();
            }
        }
    }

    void DamageFlash()
    {
        //if player has not won the game and still in game
        if (Time.time < allowDamageTime && won == false && restart == false)
        {
            if (Time.time >= flashTime)
            {
                //hide Goomba if visible, or show Goomba if hidden (flash the Goomba sprite)
                mySprite.enabled = !mySprite.enabled;

                //flash occurs every 0.2 seconds 
                flashTime = Time.time + 0.2f;
            }
        }
        else
        {
            //Goomba will show when flashing ends
            mySprite.enabled = true;
        }
    }

    //player falls and restart the game
    void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    //game start function
    void StartGame()
    {
        started = true;
        //set in game UI text
        titleText.gameObject.SetActive(false);
        instructionText.gameObject.SetActive(false);
        playerLives.gameObject.SetActive(true);

        // Resume game time
        Time.timeScale = 1f;
    }
    
    //game over function
    void GameOver()
    {
        restart = true;
        bgmSound.Stop();
        gameOverSound.Play();
        Time.timeScale = 0f;
    }

    void ResetPlayer()
    {
        //clear all movement and rigidbody inputs
        inputForce = Vector2.zero;
        myBody.linearVelocity = Vector2.zero;
        
        //clear all jump related properties
        jumpHolding = false;
        jumpPressed = false;
        onGround = false;
    }
    
    //function for the invincible star effect to stop
    void EndStar()
    {
        starTimer = 0f;
        starSound.Stop();
        starEffect.SetActive(false);
        playerLives.text = "HP: " + lives;
    }
    
    //function for picking up and shooting fireball
    void ShootFireBall()
    {
        if (hasFireBall == true)
        {
            //determine player direction and offer a float for fireball spawning direction
            float playerDirection = 1f;
            
            if(mySprite.flipX == true)
            {
                playerDirection = -1f;
            }
            //spawn the fireball slightly in front of Goomba
            Vector3 spawnPosition = transform.position;
            spawnPosition.x += 0.35f * playerDirection;
            
            //spawn fireball and offer it a horizontal speed
            Rigidbody2D shoot = Instantiate(fireBall, spawnPosition, Quaternion.identity);
            shoot.linearVelocityX = fireBallSpeed * playerDirection;
            
            //give the fireball player's audio source for
            shoot.GetComponent<Fireball>().fireBallSound = fireBallSound;
            //play fire shot sound
            fireSound.PlayOneShot(fireShot);
            
            //reset player not having fireball 
            hasFireBall = false;
            
            //disable flower ratation
            flowerEffect.SetActive(false);
        }
    }
}
